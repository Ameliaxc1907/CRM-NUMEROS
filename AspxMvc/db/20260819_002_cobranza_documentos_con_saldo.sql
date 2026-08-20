/*
   Mantiene disponibles los documentos que realmente tienen saldo pendiente.
   También recupera ventas del flujo anterior cuando conservan un acuerdo con
   cuotas por pagar, y oculta documentos ya cobrados totalmente.
*/
IF OBJECT_ID('dbo.CobranzaDocumento', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.GTCLIENTESSERVICIOS', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.CobranzaAcuerdoPago', 'U') IS NOT NULL
   AND OBJECT_ID('dbo.CobranzaAcuerdoPagoCuota', 'U') IS NOT NULL
BEGIN
    UPDATE documento
       SET documento.Activo = CASE
               WHEN documento.SaldoPendiente > 0
                AND UPPER(LTRIM(RTRIM(ISNULL(venta.estado, '')))) <> 'COTIZACION'
                AND ISNULL(venta.estado, '') <> 'ELIMINADO'
                AND
                (
                    ISNULL(venta.estadoProceso, 0) = 1
                    OR EXISTS
                    (
                        SELECT 1
                        FROM dbo.CobranzaAcuerdoPago acuerdo
                        INNER JOIN dbo.CobranzaAcuerdoPagoCuota cuota
                                ON cuota.IdAcuerdo = acuerdo.IdAcuerdo
                        WHERE acuerdo.IdDocumentoCartera = documento.IdDocumentoCartera
                          AND acuerdo.Activo = 1
                          AND acuerdo.Estado IN ('ACTIVO', 'INCUMPLIDO')
                          AND ISNULL(cuota.PagoRecibido, 0) < ISNULL(cuota.MontoCuota, 0)
                    )
                )
                   THEN 1 ELSE 0 END,
           documento.FechaActualizacion = GETDATE()
    FROM dbo.CobranzaDocumento documento
    INNER JOIN dbo.GTCLIENTESSERVICIOS venta
            ON documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
           AND documento.IdOrigen = venta.sec;
END;
GO
