-- Venta 2302, orden 66. Ejecutar en SSMS entre consultas del SRI.
-- Las huellas de las claves permiten repetir la prueba aunque cambien los IDs.
IF @@TRANCOUNT <> 0
BEGIN
    RAISERROR('Abra una sesion sin transaccion para ejecutar el script.', 16, 1);
    RETURN;
END;

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS, ANSI_PADDING, ANSI_WARNINGS, ARITHABORT, CONCAT_NULL_YIELDS_NULL, QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
SET IMPLICIT_TRANSACTIONS OFF;

USE [db_aab800_numerosacesores];
IF DB_NAME() <> N'db_aab800_numerosacesores'
    THROW 51002, 'La base de la venta 2302 no esta seleccionada.', 1;

DECLARE @VentaId int = 2302;
DECLARE @OrdenId int = 66;
DECLARE @UsuarioId int = 54; -- Admin Admin, usuario de la consulta original
DECLARE @Retirados int;
DECLARE @Activos TABLE (Id int PRIMARY KEY);
DECLARE @Huellas TABLE (Huella binary(32) PRIMARY KEY);

INSERT INTO @Huellas (Huella) VALUES
    (0xBB16A8F20DF4A82EEC273DDE0AEC9EA4BA923BA4D472B01910E3A8D97EF0FCBB),
    (0x87973995E20C7BF0F16B69A3F3A514B45127890E79F9EF14E6790EFE3870D327),
    (0x7C733696C4B0C118609DE7A58736FF5A39C3E24D18CFD9C4FF193A1F2BCD2E91),
    (0x106F712590E16128D63B8EBBB43B6E4DC38B7E3AC5A4F7A472E453DB6F1B1C8A),
    (0x04BEC47095BD5307F60043CB960AF782D663BFA176349335DB7BC8DCEB942821),
    (0xD9CBB07992FB4FDD5DC10810CCFD518CF78EB498224A6CB4E9894A59F01267F5),
    (0x58E92E53EA21A99B2A9D33F6994A8C762C334D171B0A80F4E4C9CFD773376A9B),
    (0xB4ECCC2789801144C0251FE71DB0DC60C9B38E0D51CC0D8BB7C6D46BE1D7D436),
    (0xC1F0410FDB38081FEDC79C164E145707F929688AD70B63FEB3621E046D4FE039);

BEGIN TRY
    BEGIN TRANSACTION;

    IF NOT EXISTS (
        SELECT 1
        FROM dbo.GTCLIENTESSERVICIOS v WITH (HOLDLOCK)
        JOIN dbo.GTORDENESDEVOLUCIONES o WITH (UPDLOCK, HOLDLOCK) ON o.VentaId = v.sec
        WHERE v.sec = @VentaId AND o.Id = @OrdenId AND o.Estado = 'PROCESAR'
          AND v.idServicio = 67 AND v.EsVentaDevoluciones = 1 AND v.ObligadoContabilidadIva = 0
          AND ISNULL(v.estadoEliminado, 'NO') <> 'SI'
    )
        THROW 51003, 'La venta 2302 no coincide con la orden en proceso de IVA Naturales.', 1;

    INSERT INTO @Activos (Id)
    SELECT c.Id
    FROM dbo.GTArrastreIvaComprobante c WITH (UPDLOCK, HOLDLOCK)
    JOIN @Huellas h ON h.Huella = HASHBYTES('SHA2_256', c.ClaveAccesoSRI)
    WHERE c.OrdenId = @OrdenId AND c.EstadoAuditoria NOT IN ('ANULADO', 'DESCARTADO');

    UPDATE c
    SET EstadoAuditoria = 'DESCARTADO'
    FROM dbo.GTArrastreIvaComprobante c
    JOIN @Activos a ON a.Id = c.Id
    WHERE c.EstadoAuditoria = 'PENDIENTE' AND c.PeriodoFiscalAnio = 2026
      AND c.OrigenDato = 'XML' AND c.EsElectronico = 1 AND c.ExisteEnXml = 1
      AND c.ExisteEnPdf = 0 AND c.ExisteEnLevantamientoSri = 0
      AND c.ExpedienteDocumentoId IS NULL
      AND c.ValorCompensado = 0 AND c.ValorReservado = 0 AND c.ValorSolicitado = 0
      AND c.ValorDevuelto = 0 AND c.ValorRechazado = 0
      AND NOT EXISTS (
          SELECT 1
          FROM dbo.GTArrastreIvaMovimientoComprobante m WITH (HOLDLOCK)
          WHERE m.ComprobanteId = c.Id
            AND (m.OrdenId <> @OrdenId OR m.ExpedienteDocumentoId IS NOT NULL
                 OR NOT (m.TipoMovimiento = 'INGRESO_ORIGINAL'
                         OR (m.TipoMovimiento = 'CONCILIACION' AND m.TipoDocumentoSustento = 'COTEJO_SRI')))
      );

    SET @Retirados = @@ROWCOUNT;
    IF @Retirados <> (SELECT COUNT(*) FROM @Activos)
        THROW 51004, 'Una retencion del lote fue revisada, usada o complementada. Se revierte todo el descarte.', 1;

    INSERT INTO dbo.GTArrastreIvaMovimientoComprobante
        (ComprobanteId, OrdenId, FechaMovimiento, UsuarioId, TipoMovimiento, MontoMovimiento,
         SaldoDisponibleResultante, EstadoAnterior, EstadoNuevo, TipoDocumentoSustento,
         NumeroDocumentoSustento, Observaciones)
    SELECT c.Id, @OrdenId, GETDATE(), @UsuarioId, 'DESCARTE', 0, c.ValorDisponible,
           'PENDIENTE', 'DESCARTADO', 'LIMPIEZA_CARGA',
           CONCAT(c.EstablecimientoRetencion, '-', c.PuntoEmisionRetencion, '-', c.SecuencialRetencion),
           'Descarte mediante SQL para repetir la prueba de consulta SRI de IVA Naturales.'
    FROM dbo.GTArrastreIvaComprobante c
    JOIN @Activos a ON a.Id = c.Id;

    COMMIT TRANSACTION;
    SELECT @VentaId AS VentaId, @OrdenId AS OrdenId, @Retirados AS Descartados;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
