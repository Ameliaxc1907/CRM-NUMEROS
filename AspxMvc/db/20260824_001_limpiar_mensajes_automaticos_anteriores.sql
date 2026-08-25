SET XACT_ABORT ON;
BEGIN TRANSACTION;

DELETE FROM dbo.Mensajes
WHERE
    (
        origen = 'VENTAS'
        AND
        (
            Mensaje LIKE 'Venta en flujo,%'
            OR Mensaje LIKE 'Venta en espera,%'
            OR Mensaje LIKE 'Ingreso de venta pago efectivo,%'
            OR Mensaje LIKE 'Ingreso de venta pago crédito,%'
            OR Mensaje LIKE 'Solicitud de autorización para editar venta en flujo.%'
            OR Mensaje LIKE 'Solicitud de autorización para aplicar tasa del 9%%'
            OR Mensaje LIKE 'Cotización pendiente de aprobación,%'
        )
    )
    OR
    (
        origen = 'COBRANZA'
        AND Mensaje LIKE 'Ingreso de pago, flujo aprobado,%'
    );

DELETE FROM dbo.GTFLUJOESTADO
WHERE origen = 'VENTAS'
  AND
  (
      mensajeEmisor LIKE 'Venta en flujo,%'
      OR mensajeEmisor LIKE 'Venta en espera,%'
      OR mensajeEmisor LIKE 'Venta lista para Análisis,%'
      OR mensajeEmisor LIKE 'Cotización pendiente de aprobación,%'
      OR mensajeEmisor LIKE 'Solicitud de autorización para editar venta en flujo.%'
      OR mensajeEmisor LIKE 'Venta sin anticipo pendiente de autorización excepcional.%'
      OR mensajeEmisor LIKE 'Ingreso de venta%'
  );

COMMIT TRANSACTION;
