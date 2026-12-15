using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Web;
using System.Web.Hosting;

namespace AspxMvc.Clases
{
    public class CobranzaDataAccess
    {
        private const string ConnectionName = "DB_9AE444_facturacionAvConnectionString";
        private const string SyncCacheKey = "CobranzaDataAccess.SyncDocumentos.Utc";
        private const string SyncScheduledKey = "CobranzaDataAccess.SyncDocumentos.Programada";
        private const string SyncRequestKey = "CobranzaDataAccess.SyncDocumentos.Request";
        private const string SyncForcedRequestKey = "CobranzaDataAccess.SyncDocumentos.Forzada.Request";
        private const string CotizacionCleanupRequestKey = "CobranzaDataAccess.CotizacionesLimpias.Request";
        private const string AutoReminderCacheKey = "CobranzaDataAccess.AutoReminder.Utc";
        private const string AutoReminderScheduledKey = "CobranzaDataAccess.AutoReminder.Programada";
        private const string AutoReminderRequestKey = "CobranzaDataAccess.AutoReminder.Request";
        private const string MorosidadCacheKey = "CobranzaDataAccess.EstadosMorosidad";
        private static readonly object SyncLock = new object();
        private static readonly object AutoReminderLock = new object();
        private readonly string _connectionString = ConfigurationManager.ConnectionStrings[ConnectionName].ConnectionString;
        private readonly CobranzaPrioridadService _prioridadService = new CobranzaPrioridadService();

        public string ObtenerMensajeEsquema()
        {
            return "La base de datos aun no tiene instalado el esquema de cobranza. Ejecute primero los scripts 20260708_001 al 20260708_004 en la carpeta db.";
        }

        public bool EsquemaCobranzaDisponible()
        {
            return ExisteObjeto("dbo.CobranzaDocumento", "U");
        }

        public bool EsquemaPagosCobranzaDisponible()
        {
            return ExisteObjeto("dbo.CobranzaPago", "U") && ExisteObjeto("dbo.CobranzaComprobante", "U");
        }

        public bool EsquemaRecordatoriosAutomaticosDisponible()
        {
            return ExisteObjeto("dbo.CobranzaConfiguracionRecordatorio", "U")
                && ExisteObjeto("dbo.CobranzaPlantillaCorreo", "U");
        }

        public bool EsquemaCierreDiaDisponible()
        {
            return ExisteObjeto("dbo.CobranzaBitacoraDiaria", "U");
        }

        public DataTable ObtenerEstadosMorosidad()
        {
            DataTable cache = HttpRuntime.Cache[MorosidadCacheKey] as DataTable;
            if (cache != null)
                return cache.Copy();

            DataTable estados;
            if (ExisteObjeto("dbo.CobranzaEstadoMorosidad", "U"))
            {
                estados = EjecutarTabla(
                    @"SELECT Codigo, Descripcion, DiasMoraDesde, DiasMoraHasta, AccionSugerida, EscalamientoSugerido, OrdenVisual
                      FROM dbo.CobranzaEstadoMorosidad
                      WHERE Activo = 1
                      ORDER BY OrdenVisual, Codigo",
                    null);
            }
            else
            {
                estados = CrearEstadosMorosidadPredeterminados();
            }

            HttpRuntime.Cache.Insert(MorosidadCacheKey, estados.Copy(), null, DateTime.UtcNow.AddMinutes(10), System.Web.Caching.Cache.NoSlidingExpiration);
            return estados;
        }

        public void EjecutarAutomatizacionDiaria(int usuarioSistema)
        {
            if (!EsquemaRecordatoriosAutomaticosDisponible())
                return;

            HttpContext currentContext = HttpContext.Current;
            if (currentContext != null && currentContext.Items[AutoReminderRequestKey] != null)
                return;

            DateTime hoy = DateTime.UtcNow.Date;
            DateTime ultimaEjecucion;
            if (DateTime.TryParse(Convert.ToString(HttpRuntime.Cache[AutoReminderCacheKey]), out ultimaEjecucion)
                && ultimaEjecucion.Date == hoy)
            {
                if (currentContext != null)
                    currentContext.Items[AutoReminderRequestKey] = true;
                return;
            }

            bool programar = false;
            lock (AutoReminderLock)
            {
                DateTime fechaProgramada;
                if (!DateTime.TryParse(Convert.ToString(HttpRuntime.Cache[AutoReminderCacheKey]), out ultimaEjecucion)
                    || ultimaEjecucion.Date != hoy)
                {
                    if (!DateTime.TryParse(Convert.ToString(HttpRuntime.Cache[AutoReminderScheduledKey]), out fechaProgramada)
                        || fechaProgramada.Date != hoy)
                    {
                        HttpRuntime.Cache.Insert(AutoReminderScheduledKey, DateTime.UtcNow.ToString("o"));
                        programar = true;
                    }
                }
            }

            if (programar && HostingEnvironment.IsHosted)
            {
                HostingEnvironment.QueueBackgroundWorkItem(delegate(CancellationToken cancellationToken)
                {
                    if (cancellationToken.IsCancellationRequested)
                    {
                        HttpRuntime.Cache.Remove(AutoReminderScheduledKey);
                        return;
                    }

                    try
                    {
                        new CobranzaDataAccess().GenerarRecordatoriosAutomaticos(usuarioSistema);
                        HttpRuntime.Cache.Remove(AutoReminderScheduledKey);
                    }
                    catch
                    {
                        HttpRuntime.Cache.Remove(AutoReminderScheduledKey);
                    }
                });
            }

            if (currentContext != null)
                currentContext.Items[AutoReminderRequestKey] = true;
        }

        public bool VistaCobranzaDisponible()
        {
            return ExisteObjeto("dbo.vw_CobranzaCartera", "V");
        }

        public string ObtenerMensajeEsquemaPagos()
        {
            return "La base de datos aun no tiene instalado el esquema de pagos de cobranza. Ejecute el script 20260709_001_cobranza_pagos.sql en la carpeta db.";
        }

        public string ObtenerMensajeEsquemaRecordatoriosAutomaticos()
        {
            return "La base de datos aun no tiene instalado el esquema de automatizacion de recordatorios. Ejecute el script 20260709_002_cobranza_recordatorios_auto.sql en la carpeta db.";
        }

        public string ObtenerMensajeEsquemaCierreDia()
        {
            return "La base de datos aun no tiene instalado el esquema de cierre diario. Ejecute el script 20260710_002_cobranza_cierre_dia.sql en la carpeta db.";
        }

        public void ValidarEsquema()
        {
            if (!EsquemaCobranzaDisponible())
                throw new InvalidOperationException(ObtenerMensajeEsquema());
        }

        public void SincronizarDocumentos(bool forzar = false)
        {
            if (!EsquemaCobranzaDisponible())
                return;

            HttpContext currentContext = HttpContext.Current;
            if (currentContext != null && currentContext.Items[SyncForcedRequestKey] != null)
                return;

            DesactivarCotizacionesEnCobranza();

            if (!ExisteObjeto("dbo.usp_Cobranza_SincronizarDocumentos", "P"))
                return;

            if (!forzar && currentContext != null && currentContext.Items[SyncRequestKey] != null)
                return;

            DateTime ahora = DateTime.UtcNow;
            object ultimoValor = HttpRuntime.Cache[SyncCacheKey];
            DateTime ultimo;
            if (!forzar)
            {
                if (ultimoValor != null
                    && DateTime.TryParse(Convert.ToString(ultimoValor), out ultimo)
                    && (ahora - ultimo).TotalMinutes < 10)
                {
                    if (currentContext != null)
                        currentContext.Items[SyncRequestKey] = true;
                    return;
                }

                ProgramarSincronizacionDocumentos();
                if (currentContext != null)
                    currentContext.Items[SyncRequestKey] = true;
                return;
            }

            lock (SyncLock)
            {
                bool esquemaPagos = ExisteObjeto("dbo.CobranzaPago", "U")
                    && ExisteObjeto("dbo.GTCLIENTESSERVICIOS", "U");
                bool ordenesGestionadas = esquemaPagos && ExisteObjeto("dbo.GTOrdenDevolucionGestion", "U");
                bool tieneComercialSolicitud = ExisteObjeto("dbo.ComercialSolicitudCobranza", "U");
                bool tieneGrupoTerceraEdad = ordenesGestionadas && ExisteObjeto("dbo.GTCLIENTEGRUPOTERCERAEDAD", "U");

                // Preparar consultas dependientes de esquema fuera de la transaccion para evitar conexiones anidadas.
                string sqlRecalculo = esquemaPagos ? ConsultaRecalculoCartera(ordenesGestionadas, false) : string.Empty;
                string sqlDisponibilidadVentas = ConstruirSqlDisponibilidadVentasFinalizadas(tieneComercialSolicitud);

                if (ordenesGestionadas)
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                        GestionTributaria.OrdenesDevolucionesGestionService.CrearCarterasAceptadas(db);
                }

                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    connection.Open();
                    using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted))
                    {
                        try
                        {
                            EjecutarNonQuery(connection, transaction, "EXEC dbo.usp_Cobranza_SincronizarDocumentos", null);
                            DesactivarCotizacionesEnCobranza(connection, transaction, true);
                            SincronizarDocumentosFacturacionEnCurso(connection, transaction);
                            AplicarIdentificadorProcesoVentas(connection, transaction);
                            AplicarFechaCobranzaVentasFinalizadas(connection, transaction);

                            if (esquemaPagos)
                                EjecutarNonQuery(connection, transaction, sqlRecalculo, null);

                            EjecutarNonQuery(connection, transaction, sqlDisponibilidadVentas, null);

                            if (ordenesGestionadas)
                                AplicarDisponibilidadOrdenesDevoluciones(connection, transaction, tieneGrupoTerceraEdad);

                            AplicarBloqueoContratosPendientes(connection, transaction);
                            AplicarEstadosOperativosCobranza(connection, transaction);

                            transaction.Commit();
                        }
                        catch
                        {
                            try { transaction.Rollback(); } catch { }
                            throw;
                        }
                    }
                }

                if (ordenesGestionadas)
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                        VentasFlujoService.ActualizarEstadosPagoOrdenes(db);
                }

                HttpRuntime.Cache.Insert(SyncCacheKey, DateTime.UtcNow.ToString("o"));
                HttpRuntime.Cache.Remove(SyncScheduledKey);
            }

            if (currentContext != null)
            {
                currentContext.Items[SyncRequestKey] = true;
                currentContext.Items[SyncForcedRequestKey] = true;
            }
        }

        private static string FacturacionCobrableEnCursoSql(string venta)
        {
            return $@"{venta}.estado = 'PROCESADO'
                AND {venta}.estadoProceso IN (2,3,6,7,10,11)
                AND ISNULL({venta}.estadoAprobado, '') <> 'INCOMPLETA'
                AND ISNULL({venta}.estadoEliminado, 'NO') <> 'SI'
                AND {venta}.condicionesPago = '1'
                AND EXISTS (SELECT 1 FROM dbo.GTSERVICIOS catalogo
                    WHERE catalogo.idServicio = {venta}.idServicio
                      AND LTRIM(RTRIM(catalogo.descripcion)) COLLATE Latin1_General_CI_AI = 'FACTURACION ELECTRONICA')";
        }

        private void SincronizarDocumentosFacturacionEnCurso(SqlConnection connection, SqlTransaction transaction)
        {
            EjecutarNonQuery(connection, transaction, @"
                MERGE dbo.CobranzaDocumento WITH (HOLDLOCK) AS documento
                USING (
                    SELECT venta.sec, venta.idCliente, venta.idVendedor1, venta.total,
                           COALESCE(NULLIF(LTRIM(RTRIM(venta.proceso)), ''), CONCAT('VENTA-', venta.sec)) AS Numero,
                           CAST(COALESCE(venta.FechaVenta, venta.fechaRegistro) AS date) AS Emision,
                           CAST(COALESCE(venta.FechaEntrega, venta.FechaVenta, venta.fechaRegistro) AS date) AS Vencimiento,
                           CASE WHEN venta.total > ISNULL(venta.anticipo, 0)
                                THEN venta.total - ISNULL(venta.anticipo, 0) ELSE 0 END AS SaldoInicial
                    FROM dbo.GTCLIENTESSERVICIOS venta
                    WHERE venta.idCliente > 0 AND (venta.total > 0 OR EXISTS (
                        SELECT 1 FROM dbo.CobranzaDocumento existente
                        WHERE existente.OrigenDocumento = 'GTCLIENTESSERVICIOS' AND existente.IdOrigen = venta.sec))
                      AND " + FacturacionCobrableEnCursoSql("venta") + @"
                ) AS venta ON documento.OrigenDocumento = 'GTCLIENTESSERVICIOS' AND documento.IdOrigen = venta.sec
                WHEN MATCHED THEN UPDATE SET documento.IdCliente = venta.idCliente,
                    documento.MontoOriginal = ISNULL(venta.total, 0), documento.FechaEmision = venta.Emision
                WHEN NOT MATCHED THEN INSERT (
                    IdCliente, OrigenDocumento, IdOrigen, NumeroDocumento, FechaEmision, FechaVencimiento,
                    MontoOriginal, MontoPagado, SaldoPendiente, EstadoCobranza, Activo, ResponsableCobranzaId, UsuarioRegistro)
                VALUES (venta.idCliente, 'GTCLIENTESSERVICIOS', venta.sec, venta.Numero, venta.Emision, venta.Vencimiento,
                    venta.total, 0, venta.SaldoInicial, CASE WHEN venta.SaldoInicial = 0 THEN 'COBRADO_TOTAL' ELSE 'PENDIENTE' END,
                    0, venta.idVendedor1, venta.idVendedor1);", null);
        }

        private void AplicarFechaCobranzaVentasFinalizadas(SqlConnection connection, SqlTransaction transaction)
        {
            EjecutarNonQuery(connection, transaction, @"
                IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'FechaLimiteCobroComercial') IS NOT NULL
                BEGIN
                    UPDATE documento
                       SET FechaVencimiento = CAST(COALESCE(
                               venta.FechaLimiteCobroComercial,
                               DATEADD(DAY, 10, venta.FechaFinalizacionAnalisis),
                               venta.FechaEntrega,
                               venta.FechaVenta,
                               venta.fechaRegistro) AS date),
                           FechaActualizacion = GETDATE()
                    FROM dbo.CobranzaDocumento documento
                    INNER JOIN dbo.GTCLIENTESSERVICIOS venta
                            ON documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                           AND documento.IdOrigen = venta.sec
                    WHERE documento.SaldoPendiente > 0
                      AND COALESCE(
                              venta.FechaLimiteCobroComercial,
                              DATEADD(DAY, 10, venta.FechaFinalizacionAnalisis),
                              venta.FechaEntrega,
                              venta.FechaVenta,
                              venta.fechaRegistro) IS NOT NULL;
                END", null);
        }

        private void AplicarIdentificadorProcesoVentas(SqlConnection connection, SqlTransaction transaction)
        {
            EjecutarNonQuery(connection, transaction, @"
                UPDATE documento
                   SET documento.NumeroDocumento = COALESCE(
                           NULLIF(LTRIM(RTRIM(venta.proceso)), ''),
                           CONCAT('VENTA-', venta.sec)),
                       documento.FechaActualizacion = GETDATE()
                FROM dbo.CobranzaDocumento documento
                INNER JOIN dbo.GTCLIENTESSERVICIOS venta
                        ON documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                       AND documento.IdOrigen = venta.sec
                WHERE UPPER(LTRIM(RTRIM(ISNULL(venta.estado, '')))) <> 'COTIZACION'
                  AND ISNULL(venta.estado, '') <> 'ELIMINADO';", null);
        }

        private static string ConstruirSqlDisponibilidadVentasFinalizadas(bool tieneComercialSolicitud)
        {
            string condicionSolicitudAceptada = tieneComercialSolicitud
                ? @"EXISTS
                                (
                                    SELECT 1
                                    FROM dbo.ComercialSolicitudCobranza solicitud
                                    WHERE solicitud.VentaId = venta.sec
                                      AND solicitud.Estado = 'ACEPTADA'
                                )"
                : "1 = 0";
            return @"
                UPDATE documento
                   SET documento.Activo = CASE
                           WHEN documento.SaldoPendiente > 0
                            AND UPPER(LTRIM(RTRIM(ISNULL(venta.estado, '')))) <> 'COTIZACION'
                            AND ISNULL(venta.estado, '') <> 'ELIMINADO'
                            AND
                            (
                                (ISNULL(venta.estadoProceso, 0) = 1 AND " + condicionSolicitudAceptada + @")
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
                       AND documento.IdOrigen = venta.sec;";
        }

        public static void InvalidarSincronizacionOrdenes()
        {
            HttpRuntime.Cache.Remove(SyncCacheKey);
        }

        private void AplicarDisponibilidadOrdenesDevoluciones(SqlConnection connection, SqlTransaction transaction, bool tieneGrupoTerceraEdad)
        {
            string condicionCobro = GestionTributaria.OrdenesDevolucionesGestionService.CobroDevolucionHabilitadoSql;
            string sql = @"UPDATE D SET Activo=CASE WHEN G.Aceptacion='ACEPTADA'
                    AND D.SaldoPendiente>0
                    AND ((G.Etapa IN ('EN_COBRANZA','ORDENES_ACEPTADAS','EN_SEGUIMIENTO') AND O.Estado IN ('PREANALISIS','PROCESAR'))
                        OR (G.Etapa='ACEPTADA' AND G.Departamento='ANALISIS' AND O.Estado='PROCESAR' AND V.idServicio IN (66,67,68,69))
                        OR (G.Etapa='FINALIZADA' AND O.Estado='FINALIZADO'))
                    AND ISNULL(V.estado,'') NOT IN ('ELIMINADO','COTIZACION') AND ISNULL(V.estadoEliminado,'NO')<>'SI'
                    AND (LTRIM(RTRIM(ISNULL(V.condicionesPago,'')))<>'3'
                        OR UPPER(LTRIM(RTRIM(ISNULL(V.aprobacion,'')))) LIKE 'AUTORIZADO%')
                    AND " + condicionCobro + @"
                    THEN 1 ELSE 0 END
                FROM dbo.CobranzaDocumento D JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=D.IdOrigen
                JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId=V.sec
                JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId=O.Id
                JOIN dbo.GTSERVICIOS S ON S.idServicio=V.idServicio
                " + (tieneGrupoTerceraEdad ? "LEFT JOIN dbo.GTCLIENTEGRUPOTERCERAEDAD C ON C.ClienteId=V.idCliente" : string.Empty) + @"
                WHERE D.OrigenDocumento='GTCLIENTESSERVICIOS';
                UPDATE D SET Activo=0 FROM dbo.CobranzaDocumento D
                JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec=D.IdOrigen
                WHERE D.OrigenDocumento='GTCLIENTESSERVICIOS' AND NOT " + condicionCobro + ";";
            EjecutarNonQuery(connection, transaction, sql, null);
        }

        private void DesactivarCotizacionesEnCobranza(bool forzar = false)
        {
            HttpContext contexto = HttpContext.Current;
            if (!forzar && contexto != null && contexto.Items[CotizacionCleanupRequestKey] != null)
                return;

            if (!ExisteObjeto("dbo.GTCLIENTESSERVICIOS", "U"))
                return;

            EjecutarNonQuery(ConsultaDesactivarCotizaciones, null);

            if (contexto != null)
                contexto.Items[CotizacionCleanupRequestKey] = true;
        }

        private static void DesactivarCotizacionesEnCobranza(SqlConnection connection, SqlTransaction transaction, bool forzar)
        {
            HttpContext contexto = HttpContext.Current;
            if (!forzar && contexto != null && contexto.Items[CotizacionCleanupRequestKey] != null)
                return;

            EjecutarNonQuery(connection, transaction, ConsultaDesactivarCotizaciones, null);

            if (contexto != null)
                contexto.Items[CotizacionCleanupRequestKey] = true;
        }

        private const string ConsultaDesactivarCotizaciones = @"
            UPDATE documento
              SET documento.Activo = 0,
                  documento.FechaActualizacion = GETDATE()
              FROM dbo.CobranzaDocumento documento
              INNER JOIN dbo.GTCLIENTESSERVICIOS servicio
                  ON servicio.sec = documento.IdOrigen
              WHERE documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                AND documento.Activo = 1
                AND UPPER(LTRIM(RTRIM(ISNULL(servicio.estado, '')))) = 'COTIZACION'";

        private static void AplicarBloqueoContratosPendientes(SqlConnection connection, SqlTransaction transaction)
        {
            string filtroContratoTemporal = AspxMvc.ContratoServicios.DesactivarContratoTributariaTemporalmente
                ? @" AND UPPER(LTRIM(RTRIM(ISNULL(clienteServicio.lineaServicio, '')))) COLLATE Latin1_General_100_CI_AI <> 'TRIBUTARIA'"
                : string.Empty;
            EjecutarNonQuery(
                connection,
                transaction,
                @"IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'ContratoFirmado') IS NULL
                      RETURN;

                  UPDATE documento
                  SET documento.Activo = CASE WHEN documento.Activo = 1 AND documento.SaldoPendiente > 0
                                                   AND ISNULL(clienteServicio.ContratoFirmado, 0) = 1
                                                   AND NULLIF(LTRIM(RTRIM(ISNULL(clienteServicio.ContratoArchivoRuta, ''))), '') IS NOT NULL
                                              THEN 1 ELSE 0 END,
                      documento.FechaActualizacion = GETDATE()
                  FROM dbo.CobranzaDocumento documento
                  INNER JOIN dbo.GTCLIENTESSERVICIOS clienteServicio
                      ON clienteServicio.sec = documento.IdOrigen
                  INNER JOIN dbo.GTSERVICIOS servicio
                      ON servicio.idServicio = clienteServicio.idServicio
                  WHERE documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                    AND ISNULL(clienteServicio.estado, '') <> 'ELIMINADO'
                    AND UPPER(LTRIM(RTRIM(ISNULL(clienteServicio.estado, '')))) <> 'COTIZACION'
                    AND UPPER(LTRIM(RTRIM(ISNULL(servicio.descripcion, '')))) COLLATE Latin1_General_100_CI_AI IN
                    (
                        'DECLARACION IVA', 'RECLAMO DE RENTA NATURALES', 'RECLAMO DE RENTA EMPRESAS',
                        'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS', 'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES', 'RECLAMO DE IVA NATURALES', 'RECLAMO DE IVA EMPRESAS', 'RECLAMO RENTA NATURALES',
                        'RECLAMO RENTA EMPRESAS', 'RECLAMO IVA NATURALES', 'RECLAMO IVA EMPRESAS', 'CONTABILIDAD',
                        'ASESORIA TRIBUTARIA', 'DEMANDA', 'ASESORIA LEGAL', 'CONSULTA LEGAL',
                        'TRAMITE LEGAL', 'CONTRATOS'
                    )" + filtroContratoTemporal,
                null);
        }

        private void ProgramarSincronizacionDocumentos()
        {
            bool programar = false;
            lock (SyncLock)
            {
                DateTime ultimaProgramacion;
                if (!DateTime.TryParse(Convert.ToString(HttpRuntime.Cache[SyncScheduledKey]), out ultimaProgramacion)
                    || (DateTime.UtcNow - ultimaProgramacion).TotalMinutes >= 10)
                {
                    HttpRuntime.Cache.Insert(SyncScheduledKey, DateTime.UtcNow.ToString("o"));
                    programar = true;
                }
            }

            if (!programar || !HostingEnvironment.IsHosted)
                return;

            HostingEnvironment.QueueBackgroundWorkItem(delegate(CancellationToken cancellationToken)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    HttpRuntime.Cache.Remove(SyncScheduledKey);
                    return;
                }

                try
                {
                    new CobranzaDataAccess().SincronizarDocumentos(true);
                }
                catch
                {
                    HttpRuntime.Cache.Remove(SyncScheduledKey);
                }
            });
        }

        private string ConsultaRecalculoCartera(bool ordenesGestionadas, bool soloVenta)
        {
            string grupo2 = ordenesGestionadas
                && ExisteObjeto("dbo.GTCLIENTEGRUPOTERCERAEDAD", "U")
                ? GestionTributaria.OrdenesDevolucionesGestionService.Grupo2GestionadoSql : "1=0";
            string ordenGestionada = ordenesGestionadas
                ? GestionTributaria.OrdenesDevolucionesGestionService.OrdenGestionadaSql : "1=0";
            string anticipoAplicable = "CASE WHEN " + grupo2 + " THEN 0 ELSE ISNULL(s.anticipo,0) END";

            string consultaPagosSistema = ExisteObjeto("dbo.GTPAGOSERVICIOS", "U")
                ? @"SELECT
                        d.IdDocumentoCartera,
                        SUM(ISNULL(ps.pago, 0)) AS MontoPagadoSistema
                    FROM dbo.CobranzaDocumento d
                    INNER JOIN dbo.GTCLIENTESSERVICIOS s ON s.sec = d.IdOrigen
                    LEFT JOIN dbo.GTPAGOSERVICIOS ps ON ps.idServicio = s.sec
                        AND ISNULL(ps.estado, '') <> 'ELIMINADO'
                        AND (ISNULL(ps.estado, '') <> 'ANULADO' OR NOT (" + ordenGestionada + @"))
                    WHERE d.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                    GROUP BY d.IdDocumentoCartera"
                : @"SELECT d.IdDocumentoCartera, CAST(0 AS DECIMAL(18,2)) AS MontoPagadoSistema
                    FROM dbo.CobranzaDocumento d
                    WHERE d.OrigenDocumento = 'GTCLIENTESSERVICIOS'";

            string condonaciones = ExisteObjeto("dbo.GTLiquidacionDevolucionDetalleDeuda", "U") && ExisteObjeto("dbo.GTLiquidacionDevolucion", "U")
                ? @"SELECT detalle.IdDocumentoCartera,SUM(detalle.MontoCondonado) AS MontoCondonado
                    FROM dbo.GTLiquidacionDevolucionDetalleDeuda detalle
                    JOIN dbo.GTLiquidacionDevolucion liquidacion ON liquidacion.Id=detalle.LiquidacionId
                    WHERE liquidacion.Estado='PAGADA' GROUP BY detalle.IdDocumentoCartera"
                : "SELECT CAST(0 AS int) AS IdDocumentoCartera,CAST(0 AS decimal(18,2)) AS MontoCondonado WHERE 1=0";
            return @";WITH PagosCobranza AS
                (
                    SELECT
                        cp.IdDocumentoCartera,
                        SUM(ISNULL(cp.MontoPagado, 0)) AS MontoPagadoCobranza
                    FROM dbo.CobranzaPago cp
                    WHERE ISNULL(cp.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                    GROUP BY cp.IdDocumentoCartera
                ),
                PagosSistema AS
                (
                    " + consultaPagosSistema + @"
                ),
                CondonacionesDevolucion AS (
                    " + condonaciones + @"
                ),
                Base AS
                (
                    SELECT
                        d.IdDocumentoCartera,
                        CAST(ISNULL(ps.MontoPagadoSistema, 0) AS DECIMAL(18,2)) AS MontoPagadoSistema,
                        CAST(ISNULL(pc.MontoPagadoCobranza, 0) AS DECIMAL(18,2)) AS MontoPagadoCobranza,
                        ISNULL(cd.MontoCondonado,0) AS MontoCondonado,
                        CAST(
                            CASE
                                WHEN ISNULL(s.total, 0) - (" + anticipoAplicable + @") - ISNULL(ps.MontoPagadoSistema, 0) < 0 THEN 0
                                ELSE ISNULL(s.total, 0) - (" + anticipoAplicable + @") - ISNULL(ps.MontoPagadoSistema, 0)
                            END
                            AS DECIMAL(18,2)) AS SaldoBase
                    FROM dbo.CobranzaDocumento d
                    INNER JOIN dbo.GTCLIENTESSERVICIOS s ON s.sec = d.IdOrigen
                    LEFT JOIN PagosSistema ps ON ps.IdDocumentoCartera = d.IdDocumentoCartera
                    LEFT JOIN PagosCobranza pc ON pc.IdDocumentoCartera = d.IdDocumentoCartera
                    LEFT JOIN CondonacionesDevolucion cd ON cd.IdDocumentoCartera=d.IdDocumentoCartera
                    WHERE d.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                      AND (d.Activo = 1 OR (" + ordenGestionada + @") OR (" + FacturacionCobrableEnCursoSql("s") + @"))
                      " + (soloVenta ? " AND d.IdOrigen=@VentaId " : "") + @"
                )
                UPDATE d
                SET
                    d.MontoPagado = b.MontoPagadoSistema + b.MontoPagadoCobranza,
                    d.SaldoPendiente =
                        CASE
                            WHEN b.SaldoBase - b.MontoPagadoCobranza - b.MontoCondonado < 0 THEN 0
                            ELSE b.SaldoBase - b.MontoPagadoCobranza - b.MontoCondonado
                        END,
                    d.EstadoCobranza =
                        CASE
                            WHEN b.SaldoBase - b.MontoPagadoCobranza - b.MontoCondonado <= 0 THEN 'COBRADO_TOTAL'
                            WHEN d.EstadoCobranza IN ('ACUERDO_INCUMPLIDO', 'ACUERDO_ACTIVO', 'PROMESA_INCUMPLIDA', 'PROMESA_ACTIVA', 'SUSPENDIDO', 'CANCELADO') THEN d.EstadoCobranza
                            WHEN b.MontoPagadoSistema + b.MontoPagadoCobranza > 0 THEN 'COBRADO_PARCIAL'
                            ELSE 'PENDIENTE'
                        END,
                    d.FechaActualizacion = GETDATE()
                FROM dbo.CobranzaDocumento d
                INNER JOIN Base b ON b.IdDocumentoCartera = d.IdDocumentoCartera;";
        }

        internal void RecalcularSaldoVenta(SqlConnection cn, SqlTransaction tx, int ventaId)
        {
            using (var cmd = new SqlCommand(@"UPDATE d SET MontoOriginal=v.total
FROM dbo.CobranzaDocumento d JOIN dbo.GTCLIENTESSERVICIOS v ON v.sec=d.IdOrigen AND v.idCliente=d.IdCliente
WHERE d.OrigenDocumento='GTCLIENTESSERVICIOS' AND d.IdOrigen=@VentaId;", cn, tx))
            {
                cmd.Parameters.AddWithValue("@VentaId", ventaId);
                cmd.ExecuteNonQuery();
            }
            bool gestionadas = ExisteObjeto("dbo.GTOrdenDevolucionGestion", "U");
            using (var cmd = new SqlCommand(ConsultaRecalculoCartera(gestionadas, true), cn, tx))
            {
                cmd.Parameters.AddWithValue("@VentaId", ventaId);
                cmd.ExecuteNonQuery();
            }
        }
        public DataTable ObtenerResponsablesCobranza()
        {
            return EjecutarTabla(
                "SELECT usu_secuencial, usu_nombre FROM Usuario WHERE usu_estado = 'A' ORDER BY usu_nombre",
                null);
        }

        public DataTable ObtenerResumenDashboardCobranza()
        {
            if (!VistaCobranzaDisponible())
                return new DataTable();

            SincronizarDocumentos();
            return EjecutarTabla(
                @"SELECT
                    COUNT(*) AS ProcesosActivos,
                    COUNT(*) AS ServiciosPorCobrar,
                    SUM(CASE WHEN CAST(FechaVencimiento AS DATE) = CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END) AS FacturasCobrarHoy,
                    ISNULL(SUM(CASE WHEN CAST(FechaVencimiento AS DATE) = CAST(GETDATE() AS DATE) THEN SaldoPendiente ELSE 0 END), 0) AS MontoCobrarHoy,
                    SUM(CASE WHEN DiasMora > 0 THEN 1 ELSE 0 END) AS FacturasVencidas,
                    SUM(CASE WHEN FechaUltimaGestion IS NULL THEN 1 ELSE 0 END) AS ProcesosSinGestionar,
                    ISNULL((SELECT COUNT(*) FROM dbo.CobranzaPago p WHERE p.Estado <> 'ANULADO' AND CAST(p.FechaPago AS DATE) = CAST(GETDATE() AS DATE)), 0) AS PagosHoy,
                    ISNULL((SELECT COUNT(*) FROM dbo.CobranzaPromesaPago p WHERE p.Activo = 1 AND p.Estado <> 'CUMPLIDA' AND CAST(p.FechaPromesa AS DATE) = CAST(GETDATE() AS DATE)), 0) AS PromesasHoy,
                    ISNULL((SELECT COUNT(*) FROM dbo.CobranzaPromesaPago p WHERE p.Activo = 1 AND p.Estado <> 'CUMPLIDA' AND CAST(p.FechaPromesa AS DATE) >= CAST(GETDATE() AS DATE) AND CAST(p.FechaPromesa AS DATE) < DATEADD(DAY, 8, CAST(GETDATE() AS DATE))), 0) AS PromesasSemana,
                    ISNULL((SELECT COUNT(*) FROM dbo.CobranzaPromesaPago p WHERE p.Activo = 1 AND (p.Estado = 'INCUMPLIDA' OR (p.Estado <> 'CUMPLIDA' AND CAST(p.FechaPromesa AS DATE) < CAST(GETDATE() AS DATE)))), 0) AS PromesasIncumplidas
                  FROM dbo.vw_CobranzaCartera",
                null);
        }

        public DataTable ObtenerResumenGestionCartera()
        {
            if (!EsquemaCobranzaDisponible())
                return new DataTable();

            SincronizarDocumentos(true);

            string cobradoPendienteFacturar = ExisteObjeto("dbo.CobranzaPago", "U")
                ? @"ISNULL((
                        SELECT SUM(ISNULL(p.MontoPagado, 0))
                        FROM dbo.CobranzaPago p
                        INNER JOIN dbo.CobranzaDocumento pd ON pd.IdDocumentoCartera = p.IdDocumentoCartera
                        WHERE ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                          AND pd.Activo = 1
                          AND pd.SaldoPendiente > 0
                          AND pd.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                    ), 0)"
                : "CAST(0 AS DECIMAL(18,2))";

            string clientesCobradoPendienteFacturar = ExisteObjeto("dbo.CobranzaPago", "U")
                ? @"ISNULL((
                        SELECT COUNT(DISTINCT p.IdCliente)
                        FROM dbo.CobranzaPago p
                        INNER JOIN dbo.CobranzaDocumento pd ON pd.IdDocumentoCartera = p.IdDocumentoCartera
                        WHERE ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                          AND pd.Activo = 1
                          AND pd.SaldoPendiente > 0
                          AND pd.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                    ), 0)"
                : "0";

            string sql = @"
                SELECT
                    ISNULL(SUM(CASE WHEN d.SaldoPendiente > 0 THEN d.SaldoPendiente ELSE 0 END), 0) AS TotalPorCobrar,
                    COUNT(DISTINCT CASE WHEN d.SaldoPendiente > 0 THEN d.IdCliente END) AS ClientesTotal,
                    ISNULL(SUM(CASE WHEN d.SaldoPendiente > 0 AND DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE)) BETWEEN 1 AND 30 THEN d.SaldoPendiente ELSE 0 END), 0) AS Vencido30,
                    COUNT(DISTINCT CASE WHEN d.SaldoPendiente > 0 AND DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE)) BETWEEN 1 AND 30 THEN d.IdCliente END) AS Clientes30,
                    ISNULL(SUM(CASE WHEN d.SaldoPendiente > 0 AND DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE)) BETWEEN 31 AND 60 THEN d.SaldoPendiente ELSE 0 END), 0) AS Vencido60,
                    COUNT(DISTINCT CASE WHEN d.SaldoPendiente > 0 AND DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE)) BETWEEN 31 AND 60 THEN d.IdCliente END) AS Clientes60,
                    ISNULL(SUM(CASE WHEN d.SaldoPendiente > 0 AND DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE)) BETWEEN 61 AND 90 THEN d.SaldoPendiente ELSE 0 END), 0) AS Vencido90,
                    COUNT(DISTINCT CASE WHEN d.SaldoPendiente > 0 AND DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE)) BETWEEN 61 AND 90 THEN d.IdCliente END) AS Clientes90,
                    ISNULL(SUM(CASE WHEN d.SaldoPendiente > 0 AND DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE)) > 90 THEN d.SaldoPendiente ELSE 0 END), 0) AS VencidoMas90,
                    COUNT(DISTINCT CASE WHEN d.SaldoPendiente > 0 AND DATEDIFF(DAY, d.FechaVencimiento, CAST(GETDATE() AS DATE)) > 90 THEN d.IdCliente END) AS ClientesMas90,
                    " + cobradoPendienteFacturar + @" AS CobradoPendienteFacturar,
                    " + clientesCobradoPendienteFacturar + @" AS ClientesCobradoPendienteFacturar
                FROM dbo.CobranzaDocumento d
                WHERE d.Activo = 1";

            return EjecutarTabla(sql, null);
        }

        public DataTable ObtenerCarteraCobradoPendienteFacturar()
        {
            if (!VistaCobranzaDisponible() || !ExisteObjeto("dbo.CobranzaPago", "U"))
                return new DataTable();

            // Load current balances before grouping the collection queue.
            SincronizarDocumentos(true);
            DataTable cartera = EjecutarTabla(
                @"SELECT cartera.*, documento.SaldoPendiente AS SaldoPendienteReal
                  FROM dbo.vw_CobranzaCartera cartera
                  INNER JOIN dbo.CobranzaDocumento documento
                      ON documento.IdDocumentoCartera = cartera.IdDocumentoCartera
                  WHERE documento.Activo = 1
                    AND documento.SaldoPendiente > 0
                    AND documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                    AND EXISTS
                  (
                      SELECT 1
                      FROM dbo.CobranzaPago pago
                      WHERE pago.IdDocumentoCartera = cartera.IdDocumentoCartera
                        AND ISNULL(pago.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                  )
                  ORDER BY cartera.PuntajePrioridad DESC,
                           cartera.DiasMora DESC,
                           documento.SaldoPendiente DESC,
                           cartera.Cliente",
                null);

            AplicarSaldosPendientesReales(cartera);
            EnriquecerCarteraConMorosidad(cartera);
            return cartera;
        }

        public DataTable ObtenerCarteraPrioritaria(int cantidad)
        {
            if (!VistaCobranzaDisponible())
                return ObtenerCartera(new CobranzaFiltro());

            SincronizarDocumentos();
            int limite = cantidad <= 0 ? 12 : Math.Min(cantidad, 100);
            DataTable cartera = EjecutarTabla(
                @"SELECT TOP (@Cantidad) *
                  FROM dbo.vw_CobranzaCartera
                  ORDER BY PuntajePrioridad DESC, DiasMora DESC, SaldoPendiente DESC, Cliente",
                CrearParametros(new SqlParameter("@Cantidad", limite)));
            EnriquecerCarteraConMorosidad(cartera);
            return cartera;
        }

        public DataTable ObtenerClientesCobranza()
        {
            return ObtenerClientesCobranza(string.Empty);
        }

        public DataTable ObtenerClientesCobranza(string filtroCliente)
        {
            return EjecutarTabla(
                "SELECT codCliente AS IdCliente, nombreRazonSocial AS Cliente, ISNULL(numeroIdentificacion, '') AS Identificacion FROM CLIENTES WHERE estado = 'A' AND (@FiltroCliente = '' OR nombreRazonSocial LIKE @FiltroCliente) ORDER BY nombreRazonSocial",
                CrearParametros(new SqlParameter("@FiltroCliente", "%" + (filtroCliente ?? string.Empty).Trim() + "%")));
        }

        private const string ConsultaNombreClienteCobranza =
            "SELECT TOP 1 nombreRazonSocial FROM CLIENTES WHERE codCliente = @IdCliente AND estado = 'A'";

        public string ObtenerNombreClienteCobranza(int idCliente)
        {
            if (idCliente <= 0)
                return string.Empty;

            return Convert.ToString(EjecutarEscalar(ConsultaNombreClienteCobranza,
                CrearParametros(new SqlParameter("@IdCliente", idCliente))));
        }

        public DataRow ObtenerDatosBasicosClienteCobranza(int idCliente)
        {
            if (idCliente <= 0)
                return null;

            DataTable tabla = EjecutarTabla(
                "SELECT TOP 1 codCliente AS IdCliente, LTRIM(RTRIM(ISNULL(nombreRazonSocial, ''))) AS Cliente, LTRIM(RTRIM(ISNULL(numeroIdentificacion, ''))) AS Identificacion FROM CLIENTES WHERE codCliente = @IdCliente AND estado = 'A'",
                CrearParametros(new SqlParameter("@IdCliente", idCliente)));

            return tabla.Rows.Count > 0 ? tabla.Rows[0] : null;
        }

        public int BuscarIdClienteEstadoCuenta(string criterio)
        {
            string texto = (criterio ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(texto))
                return 0;

            int sep = texto.IndexOf(" | ", StringComparison.Ordinal);
            if (sep > 0)
            {
                int idFormato;
                string prefijo = texto.Substring(0, sep).Trim();
                if (int.TryParse(prefijo, NumberStyles.None, CultureInfo.InvariantCulture, out idFormato) && idFormato > 0)
                {
                    string resto = texto.Substring(sep + 3);
                    int sep2 = resto.IndexOf(" | ", StringComparison.Ordinal);
                    string nombreEtiqueta = (sep2 >= 0 ? resto.Substring(0, sep2) : resto).Trim();

                    DataRow datos = ObtenerDatosBasicosClienteCobranza(idFormato);
                    if (datos != null && string.Equals(Convert.ToString(datos["Cliente"]).Trim(), nombreEtiqueta, StringComparison.OrdinalIgnoreCase))
                        return idFormato;
                }
            }

            int codigoNumerico;
            if (int.TryParse(texto, NumberStyles.None, CultureInfo.InvariantCulture, out codigoNumerico) && codigoNumerico > 0)
            {
                DataTable porCodigoOId = EjecutarTabla(
                    @"SELECT TOP 2 codCliente AS IdCliente
                      FROM CLIENTES
                      WHERE estado = 'A'
                        AND (codCliente = @Codigo OR LTRIM(RTRIM(ISNULL(numeroIdentificacion, ''))) = @Texto)
                      ORDER BY codCliente",
                    CrearParametros(
                        new SqlParameter("@Codigo", codigoNumerico),
                        new SqlParameter("@Texto", texto)));

                if (porCodigoOId.Rows.Count == 1)
                    return Convert.ToInt32(porCodigoOId.Rows[0]["IdCliente"]);

                if (porCodigoOId.Rows.Count > 1)
                    return 0;
            }
            else
            {
                DataTable porIdentificacion = EjecutarTabla(
                    @"SELECT TOP 2 codCliente AS IdCliente
                      FROM CLIENTES
                      WHERE estado = 'A'
                        AND LTRIM(RTRIM(ISNULL(numeroIdentificacion, ''))) = @Texto
                      ORDER BY codCliente",
                    CrearParametros(new SqlParameter("@Texto", texto)));

                if (porIdentificacion.Rows.Count == 1)
                    return Convert.ToInt32(porIdentificacion.Rows[0]["IdCliente"]);

                if (porIdentificacion.Rows.Count > 1)
                    return 0;
            }

            DataTable porNombre = EjecutarTabla(
                @"SELECT TOP 2 codCliente AS IdCliente
                  FROM CLIENTES
                  WHERE estado = 'A'
                    AND LTRIM(RTRIM(ISNULL(nombreRazonSocial, ''))) = @Texto
                  ORDER BY codCliente",
                CrearParametros(new SqlParameter("@Texto", texto)));

            if (porNombre.Rows.Count == 1)
                return Convert.ToInt32(porNombre.Rows[0]["IdCliente"]);

            return 0;
        }

        public int ObtenerIdClienteCobranza(string nombreCliente)
        {
            string texto = (nombreCliente ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(texto))
                return 0;

            DataTable table = EjecutarTabla(
                @"SELECT TOP 2 codCliente AS IdCliente
                  FROM CLIENTES
                  WHERE nombreRazonSocial = @Cliente AND estado = 'A'
                  ORDER BY codCliente",
                CrearParametros(new SqlParameter("@Cliente", texto)));

            if (table.Rows.Count == 1)
                return Convert.ToInt32(table.Rows[0]["IdCliente"]);

            return 0;
        }

        public DataTable ObtenerDocumentosSelector(int idCliente)
        {
            if (idCliente <= 0)
                return CrearTablaDocumentosSelectorVacia();

            DataTable documentos;
            if (EsquemaCobranzaDisponible())
            {
                SincronizarDocumentos(true);
                documentos = EjecutarTabla(
                    @"SELECT documento.IdDocumentoCartera, documento.NumeroDocumento, documento.FechaVencimiento, documento.MontoOriginal, documento.MontoPagado, documento.SaldoPendiente, documento.EstadoCobranza,
                             ISNULL(NULLIF(LTRIM(RTRIM(servicio.descripcion)), ''), 'Servicio sin registrar') AS Servicio
                      FROM dbo.CobranzaDocumento documento
                      LEFT JOIN dbo.GTCLIENTESSERVICIOS clienteServicio ON clienteServicio.sec = documento.IdOrigen
                          AND documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                      LEFT JOIN dbo.GTSERVICIOS servicio ON servicio.idServicio = clienteServicio.idServicio
                      WHERE documento.Activo = 1
                        AND documento.IdCliente = @IdCliente
                        AND documento.SaldoPendiente > 0
                        AND ISNULL(documento.EstadoCobranza, '') <> 'COBRADO_TOTAL'
                      ORDER BY documento.FechaVencimiento, documento.NumeroDocumento",
                    CrearParametros(new SqlParameter("@IdCliente", idCliente)));
            }
            else
            {
                documentos = EjecutarTabla(
                    @"SELECT clienteServicio.sec AS IdDocumentoCartera,
                        COALESCE(NULLIF(LTRIM(RTRIM(clienteServicio.proceso)), ''), CONCAT('VENTA-', clienteServicio.sec)) AS NumeroDocumento,
                        CAST(NULL AS DATETIME) AS FechaVencimiento,
                        CAST(ISNULL(clienteServicio.total, 0) AS DECIMAL(18, 2)) AS MontoOriginal,
                        CAST(ISNULL(clienteServicio.total, 0) - ISNULL(clienteServicio.anticipo, 0) AS DECIMAL(18, 2)) AS SaldoPendiente,
                        ISNULL(clienteServicio.estado, '') AS EstadoCobranza,
                        ISNULL(NULLIF(LTRIM(RTRIM(servicio.descripcion)), ''), 'Servicio sin registrar') AS Servicio
                      FROM GTCLIENTESSERVICIOS clienteServicio
                      LEFT JOIN GTSERVICIOS servicio ON servicio.idServicio = clienteServicio.idServicio
                      WHERE clienteServicio.idCliente = @IdCliente AND ISNULL(clienteServicio.estado, '') <> 'ELIMINADO'
                      ORDER BY clienteServicio.sec DESC",
                    CrearParametros(new SqlParameter("@IdCliente", idCliente)));
            }

            CompletarDescripcionDocumentosSelector(documentos);
            return documentos;
        }

        private static DataTable CrearTablaDocumentosSelectorVacia()
        {
            DataTable tabla = new DataTable();
            tabla.Columns.Add("IdDocumentoCartera", typeof(int));
            tabla.Columns.Add("NumeroDocumento", typeof(string));
            tabla.Columns.Add("FechaVencimiento", typeof(DateTime));
            tabla.Columns.Add("MontoOriginal", typeof(decimal));
            tabla.Columns.Add("MontoPagado", typeof(decimal));
            tabla.Columns.Add("SaldoPendiente", typeof(decimal));
            tabla.Columns.Add("EstadoCobranza", typeof(string));
            tabla.Columns.Add("Servicio", typeof(string));
            tabla.Columns.Add("Descripcion", typeof(string));
            return tabla;
        }

        private static void CompletarDescripcionDocumentosSelector(DataTable documentos)
        {
            if (documentos == null || !documentos.Columns.Contains("Descripcion"))
                documentos.Columns.Add("Descripcion", typeof(string));

            foreach (DataRow documento in documentos.Rows)
            {
                string numero = Convert.ToString(documento["NumeroDocumento"]);
                decimal saldo = documento["SaldoPendiente"] == DBNull.Value ? 0 : Convert.ToDecimal(documento["SaldoPendiente"]);
                decimal montoOriginal = documentos.Columns.Contains("MontoOriginal") && documento["MontoOriginal"] != DBNull.Value
                    ? Convert.ToDecimal(documento["MontoOriginal"])
                    : saldo;
                string vencimiento = documento["FechaVencimiento"] == DBNull.Value
                    ? "Sin fecha de vencimiento"
                    : Convert.ToDateTime(documento["FechaVencimiento"]).ToString("dd/MM/yyyy");
                string estado = Convert.ToString(documento["EstadoCobranza"]);
                string servicio = documentos.Columns.Contains("Servicio") ? Convert.ToString(documento["Servicio"]) : string.Empty;

                documento["Descripcion"] = numero + " | " + (string.IsNullOrWhiteSpace(servicio) ? "Servicio sin registrar" : servicio)
                    + " | Saldo: " + montoOriginal.ToString("N2") + " | Pendiente: " + saldo.ToString("N2") + " | Vence: " + vencimiento
                    + (string.IsNullOrWhiteSpace(estado) ? string.Empty : " | " + estado);
            }
        }

        public DataTable ObtenerDocumentosPendientesPago(int idCliente, bool soloPlazoComercial = false)
        {
            return ObtenerDocumentosPendientesPago(idCliente, soloPlazoComercial, true);
        }

        private const string FechaLimiteComercialSql = "COALESCE(clienteServicio.FechaLimiteCobroComercial, DATEADD(DAY, 10, clienteServicio.FechaFinalizacionAnalisis))";

        private string FiltroPlazoCobroComercial(bool conCartera, bool soloVentasRegulares = false, bool soloFinalizadas = false)
        {
            string solicitudes = string.Empty;
            if (!soloVentasRegulares && conCartera && ExisteObjeto("dbo.ComercialSolicitudCobranza", "U"))
            {
                string ordenGestionada = ExisteObjeto("dbo.GTOrdenDevolucionGestion", "U")
                    ? GestionTributaria.OrdenesDevolucionesGestionService.OrdenGestionadaSql.Replace("s.sec", "clienteServicio.sec")
                    : "1 = 0";
                solicitudes = @" OR EXISTS (SELECT 1 FROM dbo.ComercialSolicitudCobranza solicitud
                    WHERE solicitud.VentaId = clienteServicio.sec AND (solicitud.Estado = 'DEVUELTA_COMERCIAL'
                    OR (solicitud.Estado IN ('PENDIENTE_COMERCIAL', 'ENVIADA_COBRANZA') AND " + ordenGestionada + ")))";
            }
            string enCurso = soloFinalizadas ? string.Empty : " OR (" + FacturacionCobrableEnCursoSql("clienteServicio") + ")";
            return @" AND ((clienteServicio.estadoProceso = 1
                      AND clienteServicio.FechaFinalizacionAnalisis IS NOT NULL
                      AND ISNULL(clienteServicio.estadoEliminado, 'NO') <> 'SI'
                      AND UPPER(LTRIM(RTRIM(ISNULL(clienteServicio.estado, '')))) NOT IN ('ELIMINADO', 'COTIZACION')
                      AND (GETDATE() < " + FechaLimiteComercialSql + solicitudes + "))" + enCurso + ")"
                   + (soloVentasRegulares ? FiltroVentasRegulares() : string.Empty);
        }

        private string FiltroVentasRegulares()
        {
            string filtro = " AND clienteServicio.idServicio NOT IN ("
                + string.Join(",", GestionTributaria.OrdenesDevolucionesService.ServiciosDevolucionIds) + ")";
            if (EjecutarEscalarEntero("SELECT CASE WHEN COL_LENGTH('dbo.GTCLIENTESSERVICIOS','EsVentaDevoluciones') IS NULL THEN 0 ELSE 1 END", null) == 1)
                filtro += " AND ISNULL(clienteServicio.EsVentaDevoluciones, 0) = 0";
            if (ExisteObjeto("dbo.GTORDENESDEVOLUCIONES", "U"))
                filtro += " AND NOT EXISTS (SELECT 1 FROM dbo.GTORDENESDEVOLUCIONES orden WHERE orden.VentaId = clienteServicio.sec)";
            return filtro;
        }

        internal DataTable ObtenerCobrosPendientesComercial(string busqueda, int inicio, int cantidad, bool sincronizar)
        {
            return ObtenerDocumentosPendientesPago(0, true, sincronizar, true, busqueda, inicio, cantidad);
        }

        internal bool EsCobroPendienteComercial(int idCliente, int idDocumentoCartera)
        {
            string motivo;
            return EsElegibleEstadoCuentaComercial(idCliente, idDocumentoCartera, out motivo);
        }

        internal bool EsElegibleEstadoCuentaComercial(int idCliente, int idDocumentoCartera, out string motivoRechazo)
        {
            motivoRechazo = string.Empty;
            if (idCliente <= 0 || idDocumentoCartera <= 0)
            {
                motivoRechazo = "Parámetros inválidos para generar el estado de cuenta.";
                return false;
            }

            DataTable pendientes = ObtenerDocumentosPendientesPago(idCliente, true, false, true, string.Empty, 0, int.MaxValue);
            foreach (DataRow row in pendientes.Rows)
            {
                if (row["IdDocumentoCartera"] == DBNull.Value
                    || Convert.ToInt32(row["IdDocumentoCartera"], CultureInfo.InvariantCulture) != idDocumentoCartera)
                    continue;

                decimal saldoDisponible = row["SaldoPendiente"] == DBNull.Value
                    ? 0m
                    : Convert.ToDecimal(row["SaldoPendiente"], CultureInfo.InvariantCulture);
                decimal montoEnValidacion = row["MontoEnValidacion"] == DBNull.Value
                    ? 0m
                    : Convert.ToDecimal(row["MontoEnValidacion"], CultureInfo.InvariantCulture);

                if (montoEnValidacion > 0m || saldoDisponible <= 0m)
                {
                    motivoRechazo = "El pago ya fue registrado y el servicio se encuentra en validación de Cobranza. La asignación del pago será gestionada por el área de Cobranza.";
                    return false;
                }

                return true;
            }

            motivoRechazo = "El servicio seleccionado no pertenece a los cobros pendientes de Comercial.";
            return false;
        }

        internal DataTable ObtenerVentasFinalizadasPagadasComercial(string busqueda, int inicio, int cantidad)
        {
            if (!EsquemaCobranzaDisponible())
                return new DataTable();

            SincronizarDocumentos(true);

            string filtroPlazoComercial = FiltroPlazoCobroComercial(true, true, soloFinalizadas: true);
            string filtroRetencion = ExisteObjeto("dbo.GTLiquidacionDevolucion", "U")
                ? " AND NOT (documento.OrigenDocumento='GTCLIENTESSERVICIOS' AND "
                    + GestionTributaria.DevolucionLiquidacionService.VentaConRetencionSql("documento.IdOrigen") + ")"
                : string.Empty;

            return EjecutarTabla(
                @"SELECT documento.IdDocumentoCartera,
                         documento.IdCliente,
                         clienteServicio.sec AS VentaId,
                         documento.NumeroDocumento,
                         cliente.nombreRazonSocial AS Cliente,
                         ISNULL(NULLIF(LTRIM(RTRIM(servicio.descripcion)), ''), 'Servicio sin registrar') AS Servicio,
                         clienteServicio.FechaFinalizacionAnalisis,
                         " + FechaLimiteComercialSql + @" AS FechaLimite,
                         ISNULL(clienteServicio.total, documento.MontoOriginal) AS TotalVenta,
                         ISNULL(NULLIF(LTRIM(RTRIM(clienteServicio.EstadoPago)), ''), 'PAGADA') AS EstadoPago,
                         COUNT(*) OVER () AS TotalRegistros
                    FROM dbo.CobranzaDocumento documento
                    INNER JOIN dbo.GTCLIENTESSERVICIOS clienteServicio
                            ON documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                           AND documento.IdOrigen = clienteServicio.sec
                    INNER JOIN dbo.CLIENTES cliente
                            ON cliente.codCliente = documento.IdCliente
                    LEFT JOIN dbo.GTSERVICIOS servicio
                           ON servicio.idServicio = clienteServicio.idServicio
                   WHERE ISNULL(documento.SaldoPendiente, 0) <= 0
                     " + filtroPlazoComercial + filtroRetencion + @"
                     AND (@Busqueda = N'' OR CHARINDEX(@Busqueda, cliente.nombreRazonSocial) > 0
                          OR CHARINDEX(@Busqueda, documento.NumeroDocumento) > 0
                          OR CHARINDEX(@Busqueda, servicio.descripcion) > 0)
                   ORDER BY clienteServicio.FechaFinalizacionAnalisis DESC, documento.IdDocumentoCartera DESC
                   OFFSET @Inicio ROWS FETCH NEXT @Cantidad ROWS ONLY",
                new[]
                {
                    new SqlParameter("@Busqueda", (busqueda ?? string.Empty).Trim()),
                    new SqlParameter("@Inicio", Math.Max(0, inicio)),
                    new SqlParameter("@Cantidad", Math.Max(1, cantidad))
                });
        }

        internal DataTable ObtenerDocumentosPendientesPago(int idCliente, bool soloPlazoComercial, bool sincronizar,
            bool soloVentasRegulares = false, string busqueda = "", int inicio = 0, int cantidad = 0)
        {
            if (EsquemaCobranzaDisponible())
            {
                if (sincronizar) SincronizarDocumentos(true);
                bool admiteReservasStandBy = ExisteObjeto("dbo.CobranzaPagoValidacion", "U")
                    && ExisteObjeto("dbo.CobranzaPagoValidacionDetalle", "U");
                string saldoDisponible = admiteReservasStandBy
                    ? "CASE WHEN documento.SaldoPendiente - ISNULL(reserva.MontoReservado, 0) < 0 THEN 0 ELSE documento.SaldoPendiente - ISNULL(reserva.MontoReservado, 0) END"
                    : "documento.SaldoPendiente";
                string aplicarReservas = admiteReservasStandBy
                    ? @"OUTER APPLY
                        (
                            SELECT SUM(pendiente.MontoPagado) AS MontoReservado
                            FROM
                            (
                                SELECT validacion.MontoPagado
                                FROM dbo.CobranzaPagoValidacion validacion
                                WHERE validacion.Estado = 'STAND_BY'
                                  AND ISNULL(validacion.EsGlobal, 0) = 0
                                  AND validacion.IdDocumentoCartera = documento.IdDocumentoCartera
                                UNION ALL
                                SELECT detalle.MontoPagado
                                FROM dbo.CobranzaPagoValidacionDetalle detalle
                                INNER JOIN dbo.CobranzaPagoValidacion validacion
                                        ON validacion.IdValidacion = detalle.IdValidacion
                                WHERE validacion.Estado = 'STAND_BY'
                                  AND ISNULL(validacion.EsGlobal, 0) = 1
                                  AND detalle.IdDocumentoCartera = documento.IdDocumentoCartera
                            ) pendiente
                        ) reserva"
                    : string.Empty;
                string filtroPlazoComercial = soloPlazoComercial ? FiltroPlazoCobroComercial(true, soloVentasRegulares) : string.Empty;
                string filtroRetencion = ExisteObjeto("dbo.GTLiquidacionDevolucion", "U")
                    ? " AND NOT (documento.OrigenDocumento='GTCLIENTESSERVICIOS' AND "
                        + GestionTributaria.DevolucionLiquidacionService.VentaConRetencionSql("documento.IdOrigen") + ")" : "";
                bool bandeja = cantidad > 0;
                string datosBandeja = bandeja ? @", documento.IdCliente, cliente.nombreRazonSocial AS Cliente,
                             " + FechaLimiteComercialSql + @" AS FechaLimite,
                             CAST(documento.SaldoPendiente - (" + saldoDisponible + @") AS DECIMAL(18,2)) AS MontoEnValidacion,
                             COUNT(*) OVER () AS TotalRegistros" : string.Empty;
                string clienteBandeja = bandeja ? "INNER JOIN dbo.CLIENTES cliente ON cliente.codCliente = documento.IdCliente " : string.Empty;
                string filtroBusqueda = bandeja ? @" AND (@Busqueda = N'' OR CHARINDEX(@Busqueda, cliente.nombreRazonSocial) > 0
                             OR CHARINDEX(@Busqueda, documento.NumeroDocumento) > 0 OR CHARINDEX(@Busqueda, servicio.descripcion) > 0)" : string.Empty;
                string orden = bandeja ? " ORDER BY FechaLimite, documento.IdDocumentoCartera OFFSET @Inicio ROWS FETCH NEXT @Cantidad ROWS ONLY"
                    : " ORDER BY documento.FechaVencimiento, documento.NumeroDocumento";
                return EjecutarTabla(
                    @"SELECT documento.IdDocumentoCartera, documento.NumeroDocumento, documento.FechaVencimiento, documento.MontoOriginal,
                             CAST(" + saldoDisponible + @" AS DECIMAL(18,2)) AS SaldoPendiente, documento.EstadoCobranza,
                             ISNULL(NULLIF(LTRIM(RTRIM(servicio.descripcion)), ''), 'Servicio sin registrar') AS Servicio" + datosBandeja + @"
                      FROM dbo.CobranzaDocumento documento
                      LEFT JOIN dbo.GTCLIENTESSERVICIOS clienteServicio ON clienteServicio.sec = documento.IdOrigen
                          AND documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                      LEFT JOIN dbo.GTSERVICIOS servicio ON servicio.idServicio = clienteServicio.idServicio
                      " + clienteBandeja + aplicarReservas + @"
                      WHERE (documento.Activo = 1 OR @SoloPlazoComercial = 1)
                        AND " + (bandeja ? "documento.SaldoPendiente" : saldoDisponible) + @" > 0
                        AND (@IdCliente = 0 OR documento.IdCliente = @IdCliente)
                      " + filtroPlazoComercial + filtroRetencion + filtroBusqueda + orden,
                    CrearParametros(
                        new SqlParameter("@IdCliente", idCliente),
                        new SqlParameter("@SoloPlazoComercial", soloPlazoComercial ? 1 : 0),
                        new SqlParameter("@Busqueda", SqlDbType.NVarChar, 100) { Value = busqueda },
                        new SqlParameter("@Inicio", inicio), new SqlParameter("@Cantidad", cantidad)));
            }

            if (cantidad > 0) throw new InvalidOperationException(ObtenerMensajeEsquema());
            if (soloVentasRegulares) return new DataTable();
            string filtroFallbackComercial = soloPlazoComercial ? FiltroPlazoCobroComercial(false) : string.Empty;
            return EjecutarTabla(
                @"SELECT
                    clienteServicio.sec AS IdDocumentoCartera,
                    COALESCE(NULLIF(LTRIM(RTRIM(clienteServicio.proceso)), ''), CONCAT('VENTA-', clienteServicio.sec)) AS NumeroDocumento,
                    CAST(ISNULL(clienteServicio.total, 0) AS DECIMAL(18, 2)) AS MontoOriginal,
                    CAST(ISNULL(clienteServicio.total, 0) - ISNULL(clienteServicio.anticipo, 0) AS DECIMAL(18, 2)) AS SaldoPendiente,
                    ISNULL(NULLIF(LTRIM(RTRIM(servicio.descripcion)), ''), 'Servicio sin registrar') AS Servicio
                  FROM GTCLIENTESSERVICIOS clienteServicio
                  LEFT JOIN GTSERVICIOS servicio ON servicio.idServicio = clienteServicio.idServicio
                  WHERE (@IdCliente = 0 OR clienteServicio.idCliente = @IdCliente)
                    AND ISNULL(clienteServicio.estado, '') <> 'ELIMINADO'
                    AND UPPER(LTRIM(RTRIM(ISNULL(clienteServicio.estado, '')))) <> 'COTIZACION'
                    AND ISNULL(clienteServicio.total, 0) - ISNULL(clienteServicio.anticipo, 0) > 0
                  " + filtroFallbackComercial + @"
                  ORDER BY clienteServicio.sec DESC",
                CrearParametros(new SqlParameter("@IdCliente", idCliente)));
        }

        public DataTable ObtenerServiciosCartera()
        {
            DataTable tabla = new DataTable();
            tabla.Columns.Add("IdServicio", typeof(int));
            tabla.Columns.Add("Descripcion", typeof(string));

            if (!EsquemaCobranzaDisponible() || !ExisteObjeto("dbo.GTSERVICIOS", "U") || !ExisteObjeto("dbo.GTCLIENTESSERVICIOS", "U"))
                return tabla;

            return EjecutarTabla(
                @"SELECT DISTINCT
                        servicio.idServicio AS IdServicio,
                        LTRIM(RTRIM(servicio.descripcion)) AS Descripcion
                  FROM dbo.CobranzaDocumento documento
                  INNER JOIN dbo.GTCLIENTESSERVICIOS clienteServicio
                          ON clienteServicio.sec = documento.IdOrigen
                         AND documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                  INNER JOIN dbo.GTSERVICIOS servicio
                          ON servicio.idServicio = clienteServicio.idServicio
                  WHERE documento.Activo = 1
                    AND documento.SaldoPendiente > 0
                    AND NULLIF(LTRIM(RTRIM(servicio.descripcion)), '') IS NOT NULL
                  ORDER BY LTRIM(RTRIM(servicio.descripcion))",
                null);
        }

        public DataTable ObtenerResumenOperativoCartera()
        {
            if (!EsquemaCobranzaDisponible())
                return new DataTable();

            const string sql = @"
                WITH ClientesActivos AS
                (
                    SELECT DISTINCT IdCliente
                    FROM dbo.CobranzaDocumento
                    WHERE Activo = 1 AND SaldoPendiente > 0
                ),
                Agenda AS
                (
                    SELECT r.IdCliente,
                           SUM(CASE WHEN r.FechaRecordatorio < GETDATE() THEN 1 ELSE 0 END) AS Vencidos
                    FROM dbo.CobranzaRecordatorio r
                    INNER JOIN ClientesActivos ca ON ca.IdCliente = r.IdCliente
                    WHERE r.Activo = 1 AND r.Estado = 'PENDIENTE'
                    GROUP BY r.IdCliente
                ),
                Escritos AS
                (
                    SELECT g.IdCliente, COUNT(*) AS Total
                    FROM dbo.CobranzaGestion g
                    INNER JOIN ClientesActivos ca ON ca.IdCliente = g.IdCliente
                    WHERE UPPER(LTRIM(RTRIM(ISNULL(g.TipoGestion, '')))) IN ('WHATSAPP', 'CORREO', 'ESTADO_CUENTA')
                    GROUP BY g.IdCliente
                )
                SELECT COUNT(a.IdCliente) AS ClientesRecordatoriosActivos,
                       COUNT(CASE WHEN a.Vencidos > 0 THEN 1 END) AS ClientesRecordatoriosVencidos,
                       ISNULL(SUM(a.Vencidos), 0) AS TotalRecordatoriosVencidos,
                       ISNULL(SUM(e.Total), 0) AS EscritosEnviadosTotal,
                       COUNT(e.IdCliente) AS ClientesConEscritos,
                       COUNT(*) - COUNT(e.IdCliente) AS ClientesSinEscritos
                FROM ClientesActivos ca
                LEFT JOIN Agenda a ON a.IdCliente = ca.IdCliente
                LEFT JOIN Escritos e ON e.IdCliente = ca.IdCliente";

            return EjecutarTabla(sql, null);
        }

        public DataTable ObtenerSeguimientoClientesCartera()
        {
            DataTable tabla = new DataTable();
            tabla.Columns.Add("IdCliente", typeof(int));
            tabla.Columns.Add("EscritosEnviados", typeof(int));
            tabla.Columns.Add("UltimaGestionTexto", typeof(string));
            tabla.Columns.Add("UltimaGestionFecha", typeof(DateTime));
            tabla.Columns.Add("RecordatoriosVencidos", typeof(int));
            tabla.Columns.Add("ProximoRecordatorioFecha", typeof(DateTime));
            tabla.Columns.Add("ProximoRecordatorioAsunto", typeof(string));

            if (!EsquemaCobranzaDisponible())
                return tabla;

            string sql = @"
                ;WITH ClientesActivos AS
                (
                    SELECT DISTINCT IdCliente
                    FROM dbo.CobranzaDocumento
                    WHERE Activo = 1
                      AND SaldoPendiente > 0
                ),
                Escritos AS
                (
                    SELECT g.IdCliente, COUNT(*) AS EscritosEnviados
                    FROM dbo.CobranzaGestion g
                    INNER JOIN ClientesActivos ca ON ca.IdCliente = g.IdCliente
                    WHERE UPPER(LTRIM(RTRIM(ISNULL(g.TipoGestion, '')))) IN ('WHATSAPP', 'CORREO', 'ESTADO_CUENTA')
                    GROUP BY g.IdCliente
                ),
                UltimaGestion AS
                (
                    SELECT
                        g.IdCliente,
                        COALESCE(
                            NULLIF(LTRIM(RTRIM(g.Observacion)), ''),
                            CONCAT(g.TipoGestion, ' · ', g.Resultado)) AS UltimaGestionTexto,
                        g.FechaGestion AS UltimaGestionFecha,
                        ROW_NUMBER() OVER (PARTITION BY g.IdCliente ORDER BY g.FechaGestion DESC, g.IdGestion DESC) AS rn
                    FROM dbo.CobranzaGestion g
                    INNER JOIN ClientesActivos ca ON ca.IdCliente = g.IdCliente
                ),
                ResumenRecordatorios AS
                (
                    SELECT
                        r.IdCliente,
                        SUM(CASE WHEN r.FechaRecordatorio < GETDATE() THEN 1 ELSE 0 END) AS RecordatoriosVencidos
                    FROM dbo.CobranzaRecordatorio r
                    INNER JOIN ClientesActivos ca ON ca.IdCliente = r.IdCliente
                    WHERE r.Activo = 1
                      AND r.Estado = 'PENDIENTE'
                    GROUP BY r.IdCliente
                ),
                RecordatorioPrioritario AS
                (
                    SELECT
                        r.IdCliente,
                        r.FechaRecordatorio AS ProximoRecordatorioFecha,
                        r.Asunto AS ProximoRecordatorioAsunto,
                        ROW_NUMBER() OVER (
                            PARTITION BY r.IdCliente
                            ORDER BY CASE WHEN r.FechaRecordatorio < GETDATE() THEN 0 ELSE 1 END,
                                     r.FechaRecordatorio ASC,
                                     r.IdRecordatorio DESC
                        ) AS rn
                    FROM dbo.CobranzaRecordatorio r
                    INNER JOIN ClientesActivos ca ON ca.IdCliente = r.IdCliente
                    WHERE r.Activo = 1
                      AND r.Estado = 'PENDIENTE'
                )
                SELECT
                    ca.IdCliente,
                    ISNULL(e.EscritosEnviados, 0) AS EscritosEnviados,
                    ISNULL(ug.UltimaGestionTexto, '') AS UltimaGestionTexto,
                    ug.UltimaGestionFecha,
                    ISNULL(rr.RecordatoriosVencidos, 0) AS RecordatoriosVencidos,
                    rp.ProximoRecordatorioFecha,
                    ISNULL(rp.ProximoRecordatorioAsunto, '') AS ProximoRecordatorioAsunto
                FROM ClientesActivos ca
                LEFT JOIN Escritos e ON e.IdCliente = ca.IdCliente
                LEFT JOIN UltimaGestion ug ON ug.IdCliente = ca.IdCliente AND ug.rn = 1
                LEFT JOIN ResumenRecordatorios rr ON rr.IdCliente = ca.IdCliente
                LEFT JOIN RecordatorioPrioritario rp ON rp.IdCliente = ca.IdCliente AND rp.rn = 1";

            return EjecutarTabla(sql, null);
        }

        internal DataTable ObtenerDetallesDocumentosCliente(int idCliente)
        {
            DataTable tabla = new DataTable();
            tabla.Columns.Add("IdDocumentoCartera", typeof(int));
            tabla.Columns.Add("Detalle", typeof(string));

            if (idCliente <= 0 || !EsquemaCobranzaDisponible())
                return tabla;

            return EjecutarTabla(
                @"SELECT
                    documento.IdDocumentoCartera,
                    COALESCE(
                        NULLIF(LTRIM(RTRIM(clienteServicio.Detalle)), ''),
                        NULLIF(LTRIM(RTRIM(clienteServicio.Especificaciones)), ''),
                        NULLIF(LTRIM(RTRIM(clienteServicio.observacion)), ''),
                        NULLIF(LTRIM(RTRIM(documento.ObservacionGeneral)), ''),
                        '') AS Detalle
                  FROM dbo.CobranzaDocumento documento
                  LEFT JOIN dbo.GTCLIENTESSERVICIOS clienteServicio
                         ON clienteServicio.sec = documento.IdOrigen
                        AND documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                  WHERE documento.IdCliente = @IdCliente
                    AND documento.Activo = 1
                    AND documento.SaldoPendiente > 0",
                CrearParametros(new SqlParameter("@IdCliente", idCliente)));
        }

        public DataTable ObtenerCartera(CobranzaFiltro filtro)
        {
            if (filtro == null)
                filtro = new CobranzaFiltro();

            if (VistaCobranzaDisponible())
            {
                // Load current balances before grouping the collection queue.
                SincronizarDocumentos(true);

                StringBuilder sql = new StringBuilder();
                sql.Append(@"SELECT cartera.*,
                        documento.SaldoPendiente AS SaldoPendienteReal,
                        ISNULL(clienteServicio.idServicio, 0) AS IdServicio,
                        ISNULL(NULLIF(LTRIM(RTRIM(servicio.descripcion)), ''), 'Servicio sin registrar') AS Servicio,
                        COALESCE(
                            NULLIF(LTRIM(RTRIM(clienteServicio.Detalle)), ''),
                            NULLIF(LTRIM(RTRIM(clienteServicio.Especificaciones)), ''),
                            NULLIF(LTRIM(RTRIM(clienteServicio.observacion)), ''),
                            NULLIF(LTRIM(RTRIM(documento.ObservacionGeneral)), ''),
                            '') AS Detalle
                    FROM dbo.vw_CobranzaCartera cartera
                    INNER JOIN dbo.CobranzaDocumento documento
                        ON documento.IdDocumentoCartera = cartera.IdDocumentoCartera
                    LEFT JOIN dbo.GTCLIENTESSERVICIOS clienteServicio
                        ON clienteServicio.sec = documento.IdOrigen
                       AND documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                    LEFT JOIN dbo.GTSERVICIOS servicio
                        ON servicio.idServicio = clienteServicio.idServicio
                    WHERE documento.Activo = 1
                      AND documento.SaldoPendiente > 0");

                List<SqlParameter> parameters = new List<SqlParameter>();
                if (filtro.IdCliente > 0)
                {
                    sql.Append(" AND cartera.IdCliente = @IdCliente");
                    parameters.Add(new SqlParameter("@IdCliente", filtro.IdCliente));
                }
                if (!string.IsNullOrWhiteSpace(filtro.BusquedaGeneral))
                {
                    string textoBusqueda = filtro.BusquedaGeneral.Trim();
                    sql.Append(@" AND (
                            cartera.Cliente LIKE @BusquedaGeneral
                            OR ISNULL(cartera.Identificacion, '') LIKE @BusquedaGeneral
                            OR CONVERT(NVARCHAR(20), cartera.IdCliente) = @BusquedaGeneralExacta
                            OR ISNULL(cartera.NumeroDocumento, '') LIKE @BusquedaGeneral
                            OR ISNULL(servicio.descripcion, '') LIKE @BusquedaGeneral
                            OR ISNULL(clienteServicio.Detalle, '') LIKE @BusquedaGeneral
                            OR ISNULL(clienteServicio.observacion, '') LIKE @BusquedaGeneral
                            OR ISNULL(documento.ObservacionGeneral, '') LIKE @BusquedaGeneral
                        )");
                    parameters.Add(new SqlParameter("@BusquedaGeneral", "%" + textoBusqueda + "%"));
                    parameters.Add(new SqlParameter("@BusquedaGeneralExacta", textoBusqueda));
                }
                if (!string.IsNullOrWhiteSpace(filtro.Cliente))
                {
                    sql.Append(" AND cartera.Cliente LIKE @Cliente");
                    parameters.Add(new SqlParameter("@Cliente", "%" + filtro.Cliente.Trim() + "%"));
                }
                if (!string.IsNullOrWhiteSpace(filtro.Identificacion))
                {
                    sql.Append(" AND cartera.Identificacion LIKE @Identificacion");
                    parameters.Add(new SqlParameter("@Identificacion", "%" + filtro.Identificacion.Trim() + "%"));
                }
                if (filtro.IdServicio > 0)
                {
                    sql.Append(" AND clienteServicio.idServicio = @IdServicio");
                    parameters.Add(new SqlParameter("@IdServicio", filtro.IdServicio));
                }
                if (!string.IsNullOrWhiteSpace(filtro.FiltroAgenda))
                {
                    string agenda = filtro.FiltroAgenda.Trim().ToUpperInvariant();
                    if (agenda == "VENCIDOS" || agenda == "HOY" || agenda == "PROGRAMADOS" || agenda == "ACTIVOS")
                    {
                        sql.Append(@" AND EXISTS (
                            SELECT 1 FROM dbo.CobranzaRecordatorio rec
                            WHERE rec.IdCliente = cartera.IdCliente
                              AND rec.Activo = 1
                              AND rec.Estado = 'PENDIENTE'");
                        if (agenda == "VENCIDOS")
                            sql.Append(" AND rec.FechaRecordatorio < GETDATE()");
                        else if (agenda == "HOY")
                            sql.Append(" AND CAST(rec.FechaRecordatorio AS DATE) = CAST(GETDATE() AS DATE)");
                        else if (agenda == "PROGRAMADOS")
                            sql.Append(" AND rec.FechaRecordatorio >= GETDATE()");
                        sql.Append(")");
                    }
                }
                if (filtro.SoloConEscritos || filtro.SoloSinEscritos)
                {
                    sql.Append(filtro.SoloSinEscritos ? " AND NOT EXISTS (" : " AND EXISTS (");
                    sql.Append(@"SELECT 1 FROM dbo.CobranzaGestion g
                        WHERE g.IdCliente = cartera.IdCliente
                          AND UPPER(LTRIM(RTRIM(ISNULL(g.TipoGestion, '')))) IN ('WHATSAPP', 'CORREO', 'ESTADO_CUENTA'))");
                }
                if (!string.IsNullOrWhiteSpace(filtro.EstadoCobranza))
                {
                    sql.Append(" AND cartera.EstadoCobranza = @EstadoCobranza");
                    parameters.Add(new SqlParameter("@EstadoCobranza", filtro.EstadoCobranza.Trim()));
                }
                if (!string.IsNullOrWhiteSpace(filtro.RangoAntiguedad))
                {
                    sql.Append(" AND cartera.RangoAntiguedad = @RangoAntiguedad");
                    parameters.Add(new SqlParameter("@RangoAntiguedad", filtro.RangoAntiguedad.Trim()));
                }
                if (filtro.ResponsableCobranzaId > 0)
                {
                    sql.Append(" AND cartera.ResponsableCobranzaId = @ResponsableCobranzaId");
                    parameters.Add(new SqlParameter("@ResponsableCobranzaId", filtro.ResponsableCobranzaId));
                }
                if (!string.IsNullOrWhiteSpace(filtro.TipoCliente))
                {
                    sql.Append(" AND cartera.TipoCliente = @TipoCliente");
                    parameters.Add(new SqlParameter("@TipoCliente", filtro.TipoCliente.Trim()));
                }
                if (filtro.FechaDesde.HasValue)
                {
                    sql.Append(" AND cartera.FechaVencimiento >= @FechaDesde");
                    parameters.Add(new SqlParameter("@FechaDesde", filtro.FechaDesde.Value.Date));
                }
                if (filtro.FechaHasta.HasValue)
                {
                    sql.Append(" AND cartera.FechaVencimiento < DATEADD(DAY, 1, @FechaHasta)");
                    parameters.Add(new SqlParameter("@FechaHasta", filtro.FechaHasta.Value.Date));
                }
                if (filtro.ConPromesaActiva)
                    sql.Append(" AND cartera.IdPromesa IS NOT NULL");
                if (filtro.ConAcuerdoActivo)
                    sql.Append(" AND cartera.IdAcuerdo IS NOT NULL");
                if (filtro.SinGestionReciente)
                    sql.Append(" AND (cartera.FechaUltimaGestion IS NULL OR DATEDIFF(DAY, cartera.FechaUltimaGestion, GETDATE()) >= 7)");

                sql.Append(" ORDER BY cartera.PuntajePrioridad DESC, cartera.DiasMora DESC, documento.SaldoPendiente DESC, cartera.Cliente");
                DataTable cartera = EjecutarTabla(sql.ToString(), parameters);
                AplicarSaldosPendientesReales(cartera);
                EnriquecerCarteraConMorosidad(cartera);
                return FiltrarPorEstadoMorosidad(cartera, filtro.EstadoMorosidad);
            }

            string filtroSolicitudAceptada = ExisteObjeto("dbo.ComercialSolicitudCobranza", "U")
                ? @" AND EXISTS (SELECT 1 FROM dbo.ComercialSolicitudCobranza solicitud
                                  WHERE solicitud.VentaId = s.sec AND solicitud.Estado = 'ACEPTADA')"
                : " AND 1 = 0";
            DataTable fallback = EjecutarTabla(@"
                SELECT
                    s.sec AS IdDocumentoCartera,
                    s.idCliente AS IdCliente,
                    c.nombreRazonSocialRazonSocial AS Cliente,
                    c.numeroIdentificacion AS Identificacion,
                    c.tipo_cliente AS TipoCliente,
                    c.celular,
                    c.telefonoConvencional,
                    c.correo,
                    s.sec AS IdOrigen,
                    'GTCLIENTESSERVICIOS' AS OrigenDocumento,
                    COALESCE(NULLIF(LTRIM(RTRIM(s.proceso)), ''), CONCAT('VENTA-', s.sec)) AS NumeroDocumento,
                    CAST(ISNULL(s.fechaVenta, s.fechaRegistro) AS DATE) AS FechaEmision,
                    CAST(ISNULL(s.fechaEntrega, s.fechaVenta) AS DATE) AS FechaVencimiento,
                    ISNULL(s.total, 0) AS MontoOriginal,
                    ISNULL((SELECT SUM(ps.pago) FROM GTPAGOSERVICIOS ps WHERE ps.idServicio = s.sec AND ISNULL(ps.estado, '') <> 'ELIMINADO'), 0) AS MontoPagado,
                    CASE
                        WHEN ISNULL(s.total, 0) - ISNULL(s.anticipo, 0) - ISNULL((SELECT SUM(ps.pago) FROM GTPAGOSERVICIOS ps WHERE ps.idServicio = s.sec AND ISNULL(ps.estado, '') <> 'ELIMINADO'), 0) < 0 THEN 0
                        ELSE ISNULL(s.total, 0) - ISNULL(s.anticipo, 0) - ISNULL((SELECT SUM(ps.pago) FROM GTPAGOSERVICIOS ps WHERE ps.idServicio = s.sec AND ISNULL(ps.estado, '') <> 'ELIMINADO'), 0)
                    END AS SaldoPendiente,
                    ISNULL(s.estadoAprobado, 'PENDIENTE') AS EstadoCobranza,
                    s.idVendedor1 AS ResponsableCobranzaId,
                    ISNULL(u.usu_nombre, '') AS ResponsableCobranza,
                    NULL AS FechaUltimaGestion,
                    NULL AS UltimaGestionTipo,
                    NULL AS UltimaGestionResultado,
                    NULL AS UltimaGestionObservacion,
                    NULL AS ProximaFechaGestion,
                    NULL AS IdPromesa,
                    NULL AS FechaPromesa,
                    NULL AS MontoPrometido,
                    NULL AS EstadoPromesa,
                    NULL AS IdAcuerdo,
                    NULL AS MontoAcuerdo,
                    NULL AS NumeroCuotas,
                    NULL AS EstadoAcuerdo,
                    (SELECT COUNT(*) FROM GTCLIENTESSERVICIOS x WHERE x.idCliente = s.idCliente AND ISNULL(x.estado, '') <> 'ELIMINADO') AS DocumentosPendientesCliente,
                    0 AS SaldoPendienteCliente,
                    CASE
                        WHEN ISNULL(s.fechaEntrega, s.fechaVenta) IS NULL THEN 0
                        WHEN CAST(ISNULL(s.fechaEntrega, s.fechaVenta) AS DATE) > CAST(GETDATE() AS DATE) THEN 0
                        ELSE DATEDIFF(DAY, CAST(ISNULL(s.fechaEntrega, s.fechaVenta) AS DATE), CAST(GETDATE() AS DATE))
                    END AS DiasMora,
                    CASE
                        WHEN ISNULL(s.fechaEntrega, s.fechaVenta) IS NULL OR CAST(ISNULL(s.fechaEntrega, s.fechaVenta) AS DATE) >= CAST(GETDATE() AS DATE) THEN 'VIGENTE'
                        WHEN DATEDIFF(DAY, CAST(ISNULL(s.fechaEntrega, s.fechaVenta) AS DATE), CAST(GETDATE() AS DATE)) BETWEEN 1 AND 30 THEN '1-30'
                        WHEN DATEDIFF(DAY, CAST(ISNULL(s.fechaEntrega, s.fechaVenta) AS DATE), CAST(GETDATE() AS DATE)) BETWEEN 31 AND 60 THEN '31-60'
                        WHEN DATEDIFF(DAY, CAST(ISNULL(s.fechaEntrega, s.fechaVenta) AS DATE), CAST(GETDATE() AS DATE)) BETWEEN 61 AND 90 THEN '61-90'
                        ELSE '90+'
                    END AS RangoAntiguedad
                FROM GTCLIENTESSERVICIOS s
                INNER JOIN CLIENTES c ON c.codCliente = s.idCliente
                LEFT JOIN Usuario u ON u.usu_secuencial = s.idVendedor1
                WHERE ISNULL(s.estado, '') <> 'ELIMINADO'
                  AND ISNULL(s.total, 0) - ISNULL(s.anticipo, 0) > 0" + filtroSolicitudAceptada,
                null);

            _prioridadService.AplicarPrioridad(fallback);
            EnriquecerCarteraConMorosidad(fallback);
            return FiltrarCarteraFallback(fallback, filtro);
        }

        public DataRow ObtenerDetalleDocumento(int idDocumentoCartera)
        {
            if (VistaCobranzaDisponible())
            {
                SincronizarDocumentos();
                bool tieneTelefonos = ExisteObjeto("dbo.GTTELEFONOSPARAM", "U");
                bool tieneCorreos = ExisteObjeto("dbo.GTEMAILPARAM", "U");
                string sqlDetalle = @"SELECT cartera.*,
                    ISNULL(NULLIF(LTRIM(RTRIM(servicio.descripcion)), ''), 'Servicio sin registrar') AS Servicio,
                    documento.MontoOriginal AS MontoOriginalReal,
                    documento.SaldoPendiente AS SaldoPendienteReal";

                if (tieneTelefonos)
                {
                    sqlDetalle += @",
                        COALESCE(NULLIF(LTRIM(RTRIM(cartera.celular)), ''),
                            (SELECT TOP 1 telefono.descripcion
                             FROM dbo.GTTELEFONOSPARAM telefono
                             WHERE telefono.idCliente = cartera.IdCliente
                               AND telefono.estado = 1
                               AND LOWER(ISNULL(telefono.tipo, '')) = 'movil'
                               AND NULLIF(LTRIM(RTRIM(telefono.descripcion)), '') IS NOT NULL
                             ORDER BY telefono.sec DESC),
                            (SELECT TOP 1 telefono.descripcion
                             FROM dbo.GTTELEFONOSPARAM telefono
                             WHERE telefono.idCliente = cartera.IdCliente
                               AND telefono.estado = 1
                               AND NULLIF(LTRIM(RTRIM(telefono.descripcion)), '') IS NOT NULL
                             ORDER BY telefono.sec DESC)) AS TelefonoMovilCobranza,
                        COALESCE(NULLIF(LTRIM(RTRIM(cartera.telefonoConvencional)), ''),
                            (SELECT TOP 1 telefono.descripcion
                             FROM dbo.GTTELEFONOSPARAM telefono
                             WHERE telefono.idCliente = cartera.IdCliente
                               AND telefono.estado = 1
                               AND LOWER(ISNULL(telefono.tipo, '')) = 'fijo'
                               AND NULLIF(LTRIM(RTRIM(telefono.descripcion)), '') IS NOT NULL
                             ORDER BY telefono.sec DESC)) AS TelefonoFijoCobranza";
                }

                if (tieneCorreos)
                {
                    sqlDetalle += @",
                        COALESCE(NULLIF(LTRIM(RTRIM(cartera.correo)), ''),
                            (SELECT TOP 1 email.descripcion
                             FROM dbo.GTEMAILPARAM email
                             WHERE email.idCliente = cartera.IdCliente
                               AND email.estado = 1
                               AND NULLIF(LTRIM(RTRIM(email.descripcion)), '') IS NOT NULL
                             ORDER BY email.sec DESC)) AS CorreoCobranza";
                }

                sqlDetalle += @"
                    FROM dbo.vw_CobranzaCartera cartera
                    LEFT JOIN dbo.CobranzaDocumento documento ON documento.IdDocumentoCartera = cartera.IdDocumentoCartera
                    LEFT JOIN dbo.GTCLIENTESSERVICIOS clienteServicio ON clienteServicio.sec = documento.IdOrigen
                        AND documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                    LEFT JOIN dbo.GTSERVICIOS servicio ON servicio.idServicio = clienteServicio.idServicio
                    WHERE cartera.IdDocumentoCartera = @IdDocumentoCartera";
                DataTable tabla = EjecutarTabla(
                    sqlDetalle,
                    CrearParametros(new SqlParameter("@IdDocumentoCartera", idDocumentoCartera)));
                EnriquecerCarteraConMorosidad(tabla);
                if (tabla.Rows.Count > 0)
                    return tabla.Rows[0];
            }

            DataTable fallback = ObtenerCartera(new CobranzaFiltro());
            foreach (DataRow row in fallback.Rows)
            {
                if (Convert.ToInt32(row["IdDocumentoCartera"]) == idDocumentoCartera)
                    return row;
            }

            return null;
        }

        public DataRow ObtenerDetalleDocumentoCobroComercial(int idDocumentoCartera)
        {
            return ObtenerDetalleDocumentoCobroComercial(idDocumentoCartera, false);
        }

        internal DataRow ObtenerDetalleDocumentoCobroComercial(int idDocumentoCartera, bool soloVentasRegulares)
        {
            if (!EsquemaCobranzaDisponible() || idDocumentoCartera <= 0)
                return null;

            SincronizarDocumentos(true);
            DataTable tabla = EjecutarTabla(
                @"SELECT TOP 1
                        cliente.nombreRazonSocial AS Cliente,
                        documento.NumeroDocumento,
                        documento.MontoOriginal,
                        documento.SaldoPendiente,
                        documento.EstadoCobranza,
                        documento.FechaVencimiento,
                        CASE
                            WHEN documento.FechaVencimiento IS NULL
                              OR CAST(documento.FechaVencimiento AS DATE) > CAST(GETDATE() AS DATE) THEN 0
                            ELSE DATEDIFF(DAY, CAST(documento.FechaVencimiento AS DATE), CAST(GETDATE() AS DATE))
                        END AS DiasMora,
                        ISNULL(NULLIF(LTRIM(RTRIM(servicio.descripcion)), ''), 'Servicio sin registrar') AS Servicio
                  FROM dbo.CobranzaDocumento documento
                  INNER JOIN dbo.GTCLIENTESSERVICIOS clienteServicio
                          ON clienteServicio.sec = documento.IdOrigen
                         AND documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                  INNER JOIN dbo.CLIENTES cliente ON cliente.codCliente = documento.IdCliente
                  LEFT JOIN dbo.GTSERVICIOS servicio ON servicio.idServicio = clienteServicio.idServicio
                  WHERE documento.IdDocumentoCartera = @IdDocumentoCartera
                    AND documento.SaldoPendiente > 0" + FiltroPlazoCobroComercial(true, soloVentasRegulares),
                CrearParametros(new SqlParameter("@IdDocumentoCartera", idDocumentoCartera)));
            return tabla.Rows.Count > 0 ? tabla.Rows[0] : null;
        }

        public DataTable ObtenerDocumentosCliente(int idCliente)
        {
            if (VistaCobranzaDisponible())
            {
                SincronizarDocumentos();
                return EjecutarTabla(
                    @"SELECT cartera.IdDocumentoCartera, cartera.NumeroDocumento, cartera.FechaVencimiento,
                             documento.SaldoPendiente AS SaldoPendiente, cartera.EstadoCobranza, cartera.DiasMora
                      FROM dbo.vw_CobranzaCartera cartera
                      INNER JOIN dbo.CobranzaDocumento documento
                          ON documento.IdDocumentoCartera = cartera.IdDocumentoCartera
                      WHERE cartera.IdCliente = @IdCliente
                        AND documento.Activo = 1
                        AND documento.SaldoPendiente > 0
                      ORDER BY cartera.PuntajePrioridad DESC, cartera.SaldoPendiente DESC",
                    CrearParametros(new SqlParameter("@IdCliente", idCliente)));
            }

            DataTable cartera = ObtenerCartera(new CobranzaFiltro { IdCliente = idCliente });
            return cartera;
        }

        public DataTable ObtenerHistorialGestiones(int idDocumentoCartera, int idCliente)
        {
            if (!EsquemaCobranzaDisponible())
                return CrearTablaHistorialVacia();

            return EjecutarTabla(
                @"SELECT TOP 200
                    IdGestion,
                    TipoGestion,
                    Resultado,
                    Observacion,
                    ProximaFechaGestion,
                    FechaGestion,
                    ISNULL((SELECT usu_nombre FROM Usuario WHERE usu_secuencial = UsuarioGestion), '') AS UsuarioGestionNombre
                  FROM dbo.CobranzaGestion
                  WHERE (@IdDocumentoCartera = 0 OR IdDocumentoCartera = @IdDocumentoCartera)
                    AND (@IdCliente = 0 OR IdCliente = @IdCliente)
                  ORDER BY FechaGestion DESC, IdGestion DESC",
                CrearParametros(
                    new SqlParameter("@IdDocumentoCartera", idDocumentoCartera),
                    new SqlParameter("@IdCliente", idCliente)));
        }

        public DataTable ObtenerPromesas(int idCliente, int idDocumentoCartera, string estado)
        {
            return ObtenerPromesas(idCliente, idDocumentoCartera, estado, 0);
        }

        internal DataTable ObtenerPromesas(int idCliente, int idDocumentoCartera, string estado, int idPromesa)
        {
            if (!EsquemaCobranzaDisponible())
                return CrearTablaPromesasVacia();

            return EjecutarTabla(
                @"SELECT
                    p.IdPromesa,
                    p.IdDocumentoCartera,
                    p.IdCliente,
                    ISNULL(cli.nombreRazonSocial, '') AS Cliente,
                    ISNULL(doc.NumeroDocumento, '') AS NumeroDocumento,
                    p.FechaPromesa,
                    p.MontoPrometido,
                    p.Estado,
                    p.Observacion,
                    p.FechaCumplimiento,
                    p.MotivoIncumplimiento,
                    ISNULL((SELECT usu_nombre FROM Usuario WHERE usu_secuencial = p.UsuarioRegistro), '') AS UsuarioRegistroNombre,
                    p.FechaRegistro
                  FROM dbo.CobranzaPromesaPago p
                  LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                  LEFT JOIN dbo.CLIENTES cli ON cli.codCliente = p.IdCliente
                  WHERE p.Activo = 1
                    AND (@IdCliente = 0 OR p.IdCliente = @IdCliente)
                    AND (@IdDocumentoCartera = 0 OR p.IdDocumentoCartera = @IdDocumentoCartera)
                    AND (@Estado = '' OR p.Estado = @Estado)
                    AND (@IdPromesa = 0 OR p.IdPromesa = @IdPromesa)
                  ORDER BY p.FechaPromesa DESC, p.IdPromesa DESC",
                CrearParametros(
                    new SqlParameter("@IdCliente", idCliente),
                    new SqlParameter("@IdDocumentoCartera", idDocumentoCartera),
                    new SqlParameter("@Estado", estado ?? string.Empty),
                    new SqlParameter("@IdPromesa", idPromesa)));
        }

        public DataTable ObtenerAcuerdos(int idCliente, int idDocumentoCartera, string estado)
        {
            if (!EsquemaCobranzaDisponible())
                return CrearTablaAcuerdosVacia();

            return EjecutarTabla(
                @"SELECT
                    a.IdAcuerdo,
                    a.IdCliente,
                    a.IdDocumentoCartera,
                    ISNULL(cli.nombreRazonSocial, '') AS Cliente,
                    ISNULL(doc.NumeroDocumento, '') AS NumeroDocumento,
                    a.MontoTotal,
                    a.MontoInicial,
                    a.NumeroCuotas,
                    a.FechaInicio,
                    a.Estado,
                    a.Observacion,
                    a.FechaRegistro,
                    ISNULL((SELECT usu_nombre FROM Usuario WHERE usu_secuencial = a.UsuarioRegistro), '') AS UsuarioRegistroNombre
                  FROM dbo.CobranzaAcuerdoPago a
                  LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = a.IdDocumentoCartera
                  LEFT JOIN dbo.CLIENTES cli ON cli.codCliente = a.IdCliente
                  WHERE a.Activo = 1
                    AND (@IdCliente = 0 OR a.IdCliente = @IdCliente)
                    AND (@IdDocumentoCartera = 0 OR a.IdDocumentoCartera = @IdDocumentoCartera)
                    AND (@Estado = '' OR a.Estado = @Estado)
                  ORDER BY a.FechaRegistro DESC, a.IdAcuerdo DESC",
                CrearParametros(
                    new SqlParameter("@IdCliente", idCliente),
                    new SqlParameter("@IdDocumentoCartera", idDocumentoCartera),
                    new SqlParameter("@Estado", estado ?? string.Empty)));
        }

        public DataTable ObtenerCuotasAcuerdo(int idAcuerdo)
        {
            if (!EsquemaCobranzaDisponible())
                return CrearTablaCuotasVacia();

            return EjecutarTabla(
                @"SELECT IdCuota, IdAcuerdo, NumeroCuota, FechaVencimiento, MontoCuota, PagoRecibido, Estado, FechaPago
                  FROM dbo.CobranzaAcuerdoPagoCuota
                  WHERE IdAcuerdo = @IdAcuerdo
                  ORDER BY NumeroCuota",
                CrearParametros(new SqlParameter("@IdAcuerdo", idAcuerdo)));
        }

        public DataTable ObtenerRecordatorios(int idCliente, int responsableId, string estado)
        {
            if (!EsquemaCobranzaDisponible())
                return CrearTablaRecordatoriosVacia();

            if (EsquemaRecordatoriosAutomaticosDisponible())
            {
                return EjecutarTabla(
                    @"SELECT
                        r.IdRecordatorio,
                        r.IdCliente,
                        r.IdDocumentoCartera,
                        ISNULL(cli.nombreRazonSocial, '') AS Cliente,
                        ISNULL(doc.NumeroDocumento, '') AS NumeroDocumento,
                        r.FechaRecordatorio,
                        r.Asunto,
                        r.Descripcion,
                        r.Estado,
                        r.UsuarioAsignado,
                        ISNULL((SELECT usu_nombre FROM Usuario WHERE usu_secuencial = r.UsuarioAsignado), '') AS Responsable,
                        r.FechaRegistro,
                        r.EsAutomatico,
                        ISNULL(r.CodigoRegla, '') AS CodigoRegla,
                        ISNULL(r.Prioridad, '') AS Prioridad,
                        ISNULL(r.EntidadOrigen, '') AS EntidadOrigen,
                        ISNULL(r.IdEntidadOrigen, 0) AS IdEntidadOrigen
                      FROM dbo.CobranzaRecordatorio r
                      LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = r.IdDocumentoCartera
                      LEFT JOIN dbo.CLIENTES cli ON cli.codCliente = r.IdCliente
                      WHERE r.Activo = 1
                        AND (@IdCliente = 0 OR r.IdCliente = @IdCliente)
                        AND (@ResponsableId = 0 OR r.UsuarioAsignado = @ResponsableId)
                        AND (@Estado = '' OR r.Estado = @Estado)
                      ORDER BY
                        CASE ISNULL(r.Prioridad, '')
                            WHEN 'CRITICA' THEN 1
                            WHEN 'ALTA' THEN 2
                            WHEN 'MEDIA' THEN 3
                            ELSE 4
                        END,
                        r.FechaRecordatorio ASC,
                        r.IdRecordatorio DESC",
                    CrearParametros(
                        new SqlParameter("@IdCliente", idCliente),
                        new SqlParameter("@ResponsableId", responsableId),
                        new SqlParameter("@Estado", estado ?? string.Empty)));
            }

            return EjecutarTabla(
                @"SELECT
                    r.IdRecordatorio,
                    r.IdCliente,
                    r.IdDocumentoCartera,
                    ISNULL(cli.nombreRazonSocial, '') AS Cliente,
                    ISNULL(doc.NumeroDocumento, '') AS NumeroDocumento,
                    r.FechaRecordatorio,
                    r.Asunto,
                    r.Descripcion,
                    r.Estado,
                    r.UsuarioAsignado,
                    ISNULL((SELECT usu_nombre FROM Usuario WHERE usu_secuencial = r.UsuarioAsignado), '') AS Responsable,
                    r.FechaRegistro
                  FROM dbo.CobranzaRecordatorio r
                  LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = r.IdDocumentoCartera
                  LEFT JOIN dbo.CLIENTES cli ON cli.codCliente = r.IdCliente
                  WHERE r.Activo = 1
                    AND (@IdCliente = 0 OR r.IdCliente = @IdCliente)
                    AND (@ResponsableId = 0 OR r.UsuarioAsignado = @ResponsableId)
                    AND (@Estado = '' OR r.Estado = @Estado)
                  ORDER BY r.FechaRecordatorio ASC, r.IdRecordatorio DESC",
                CrearParametros(
                    new SqlParameter("@IdCliente", idCliente),
                    new SqlParameter("@ResponsableId", responsableId),
                    new SqlParameter("@Estado", estado ?? string.Empty)));
        }

        public DataTable ObtenerBitacora(string entidad, int idEntidad)
        {
            if (!EsquemaCobranzaDisponible())
                return CrearTablaBitacoraVacia();

            return EjecutarTabla(
                @"SELECT TOP 300
                    IdBitacora,
                    EntidadAfectada,
                    IdEntidad,
                    Accion,
                    ValorAnterior,
                    ValorNuevo,
                    UsuarioId,
                    ISNULL((SELECT usu_nombre FROM Usuario WHERE usu_secuencial = UsuarioId), '') AS UsuarioNombre,
                    Fecha,
                    Observacion
                  FROM dbo.CobranzaBitacora
                  WHERE (@Entidad = '' OR EntidadAfectada = @Entidad)
                    AND (@IdEntidad = 0 OR IdEntidad = @IdEntidad)
                  ORDER BY Fecha DESC, IdBitacora DESC",
                CrearParametros(
                    new SqlParameter("@Entidad", entidad ?? string.Empty),
                    new SqlParameter("@IdEntidad", idEntidad)));
        }

        public DataTable ObtenerKpiCobradoPendienteFacturar(CobranzaFiltro filtro)
        {
            if (!VistaCobranzaDisponible() || !ExisteObjeto("dbo.CobranzaPago", "U"))
            {
                return EjecutarTabla(
                    "SELECT CAST(0 AS DECIMAL(18,2)) AS MontoCobrado, CAST(0 AS INT) AS TotalClientes",
                    null);
            }

            SincronizarDocumentos();
            StringBuilder sql = new StringBuilder(@"
                SELECT
                    CAST(ISNULL(SUM(x.MontoCobrado), 0) AS DECIMAL(18,2)) AS MontoCobrado,
                    COUNT(DISTINCT x.IdCliente) AS TotalClientes
                FROM
                (
                    SELECT c.IdCliente, c.IdDocumentoCartera, SUM(ISNULL(p.MontoPagado, 0)) AS MontoCobrado
                    FROM dbo.vw_CobranzaCartera c
                    INNER JOIN dbo.CobranzaPago p ON p.IdDocumentoCartera = c.IdDocumentoCartera
                    WHERE c.SaldoPendiente > 0
                      AND c.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                      AND ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')");
            List<SqlParameter> parameters = new List<SqlParameter>();
            AgregarFiltrosKpi(sql, parameters, filtro, "c");
            sql.Append(@"
                    GROUP BY c.IdCliente, c.IdDocumentoCartera
                ) x");
            return EjecutarTabla(sql.ToString(), parameters);
        }

        public DataTable ObtenerKpiEvolucionCartera(CobranzaFiltro filtro)
        {
            if (!VistaCobranzaDisponible())
                return new DataTable();

            SincronizarDocumentos();
            bool pagosDisponibles = ExisteObjeto("dbo.CobranzaPago", "U");
            StringBuilder sql = new StringBuilder(@"
                ;WITH Numeros(N) AS
                (
                    SELECT 11 UNION ALL SELECT 10 UNION ALL SELECT 9 UNION ALL SELECT 8
                    UNION ALL SELECT 7 UNION ALL SELECT 6 UNION ALL SELECT 5 UNION ALL SELECT 4
                    UNION ALL SELECT 3 UNION ALL SELECT 2 UNION ALL SELECT 1 UNION ALL SELECT 0
                ),
                Meses AS
                (
                    SELECT DATEADD(MONTH, -N, DATEADD(MONTH, DATEDIFF(MONTH, 0, @HastaGrafico), 0)) AS InicioMes
                    FROM Numeros
                ),
                CarteraFiltrada AS
                (
                    SELECT c.*
                    FROM dbo.vw_CobranzaCartera c
                    WHERE 1 = 1");
            List<SqlParameter> parameters = new List<SqlParameter>();
            DateTime hastaGrafico = filtro != null && filtro.FechaHasta.HasValue ? filtro.FechaHasta.Value : DateTime.Today;
            parameters.Add(new SqlParameter("@HastaGrafico", hastaGrafico));
            AgregarFiltrosKpi(sql, parameters, filtro, "c");
            sql.Append(@"
                )
                SELECT
                    m.InicioMes,
                    CAST(ISNULL((
                        SELECT SUM(ISNULL(cf.SaldoPendiente, 0))
                        FROM CarteraFiltrada cf
                        WHERE cf.FechaEmision >= m.InicioMes
                          AND cf.FechaEmision < DATEADD(MONTH, 1, m.InicioMes)
                    ), 0) AS DECIMAL(18,2)) AS SaldoCartera,");

            if (pagosDisponibles)
            {
                sql.Append(@"
                    CAST(ISNULL((
                        SELECT SUM(ISNULL(p.MontoPagado, 0))
                        FROM dbo.CobranzaPago p
                        INNER JOIN CarteraFiltrada cf ON cf.IdDocumentoCartera = p.IdDocumentoCartera
                        WHERE ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                          AND p.FechaPago >= m.InicioMes
                          AND p.FechaPago < DATEADD(MONTH, 1, m.InicioMes)
                    ), 0) AS DECIMAL(18,2)) AS MontoCobrado");
            }
            else
            {
                sql.Append(" CAST(0 AS DECIMAL(18,2)) AS MontoCobrado");
            }

            sql.Append(@"
                FROM Meses m
                ORDER BY m.InicioMes");
            return EjecutarTabla(sql.ToString(), parameters);
        }

        public DataTable ObtenerKpiGestionesMes(CobranzaFiltro filtro)
        {
            if (!EsquemaCobranzaDisponible())
                return new DataTable();

            DateTime hoy = DateTime.Today;
            DateTime gestionDesde = filtro != null && filtro.FechaDesde.HasValue
                ? filtro.FechaDesde.Value.Date
                : new DateTime(hoy.Year, hoy.Month, 1);
            DateTime gestionHasta = filtro != null && filtro.FechaHasta.HasValue
                ? filtro.FechaHasta.Value.Date
                : hoy;

            StringBuilder sql = new StringBuilder(@"
                SELECT
                    g.TipoGestion,
                    COUNT(*) AS TotalGestiones,
                    CAST(COUNT(*) * 100.0 / NULLIF(SUM(COUNT(*)) OVER (), 0) AS DECIMAL(8,2)) AS Porcentaje
                FROM dbo.CobranzaGestion g
                LEFT JOIN dbo.vw_CobranzaCartera c ON c.IdDocumentoCartera = g.IdDocumentoCartera
                WHERE g.FechaGestion >= @GestionDesde
                  AND g.FechaGestion < DATEADD(DAY, 1, @GestionHasta)");
            List<SqlParameter> parameters = CrearParametros(
                new SqlParameter("@GestionDesde", gestionDesde),
                new SqlParameter("@GestionHasta", gestionHasta));
            AgregarFiltrosKpiSinFecha(sql, parameters, filtro, "c");
            sql.Append(@"
                GROUP BY g.TipoGestion
                ORDER BY COUNT(*) DESC, g.TipoGestion");
            return EjecutarTabla(sql.ToString(), parameters);
        }

        public DataTable ObtenerKpiResumenAcuerdos(CobranzaFiltro filtro)
        {
            if (!EsquemaCobranzaDisponible())
                return new DataTable();

            StringBuilder sql = new StringBuilder(@"
                ;WITH AcuerdosBase AS
                (
                    SELECT
                        a.IdAcuerdo,
                        a.Activo,
                        UPPER(ISNULL(a.Estado, '')) AS Estado,
                        CASE WHEN ISNULL(cuotas.CuotasVencidas, 0) > 0 THEN 1 ELSE 0 END AS TieneCuotaVencida
                    FROM dbo.CobranzaAcuerdoPago a
                    LEFT JOIN dbo.vw_CobranzaCartera c ON c.IdDocumentoCartera = a.IdDocumentoCartera
                    OUTER APPLY
                    (
                        SELECT COUNT(*) AS CuotasVencidas
                        FROM dbo.CobranzaAcuerdoPagoCuota q
                        WHERE q.IdAcuerdo = a.IdAcuerdo
                          AND UPPER(ISNULL(q.Estado, 'PENDIENTE')) NOT IN ('PAGADA', 'PAGADO', 'CUMPLIDA')
                          AND CAST(q.FechaVencimiento AS DATE) < CAST(GETDATE() AS DATE)
                    ) cuotas
                    WHERE ISNULL(a.Activo, 1) = 1");
            List<SqlParameter> parameters = new List<SqlParameter>();
            AgregarFiltrosKpi(sql, parameters, filtro, "c");
            sql.Append(@"
                )
                SELECT
                    ISNULL(SUM(CASE
                        WHEN Estado IN ('CUMPLIDO', 'PAGADO', 'CERRADO') THEN 1
                        ELSE 0 END), 0) AS AlDia,
                    ISNULL(SUM(CASE
                        WHEN Activo = 1
                         AND Estado NOT IN ('CUMPLIDO', 'PAGADO', 'CERRADO', 'INCUMPLIDO', 'ANULADO')
                         AND TieneCuotaVencida = 0 THEN 1
                        ELSE 0 END), 0) AS EnCurso,
                    ISNULL(SUM(CASE
                        WHEN Estado = 'INCUMPLIDO' OR TieneCuotaVencida = 1 THEN 1
                        ELSE 0 END), 0) AS Incumplidas
                FROM AcuerdosBase");
            return EjecutarTabla(sql.ToString(), parameters);
        }

        public DataTable ObtenerKpiResumenPromesas(CobranzaFiltro filtro)
        {
            if (!EsquemaCobranzaDisponible())
                return new DataTable();

            StringBuilder sql = new StringBuilder(@"
                SELECT
                    SUM(CASE
                        WHEN UPPER(ISNULL(p.Estado, '')) IN ('CUMPLIDA', 'PAGADA', 'CUMPLIDO') THEN 1
                        ELSE 0 END) AS AlDia,
                    SUM(CASE
                        WHEN ISNULL(p.Activo, 1) = 1
                         AND UPPER(ISNULL(p.Estado, '')) NOT IN ('CUMPLIDA', 'PAGADA', 'CUMPLIDO', 'INCUMPLIDA', 'ANULADA')
                         AND CAST(p.FechaPromesa AS DATE) >= CAST(GETDATE() AS DATE) THEN 1
                        ELSE 0 END) AS EnCurso,
                    SUM(CASE
                        WHEN UPPER(ISNULL(p.Estado, '')) = 'INCUMPLIDA'
                          OR (UPPER(ISNULL(p.Estado, '')) NOT IN ('CUMPLIDA', 'PAGADA', 'CUMPLIDO', 'ANULADA')
                              AND CAST(p.FechaPromesa AS DATE) < CAST(GETDATE() AS DATE)) THEN 1
                        ELSE 0 END) AS Incumplidas
                FROM dbo.CobranzaPromesaPago p
                LEFT JOIN dbo.vw_CobranzaCartera c ON c.IdDocumentoCartera = p.IdDocumentoCartera
                WHERE ISNULL(p.Activo, 1) = 1");
            List<SqlParameter> parameters = new List<SqlParameter>();
            AgregarFiltrosKpi(sql, parameters, filtro, "c");
            return EjecutarTabla(sql.ToString(), parameters);
        }

        private static void AgregarFiltrosKpi(
            StringBuilder sql,
            List<SqlParameter> parameters,
            CobranzaFiltro filtro,
            string alias)
        {
            AgregarFiltrosKpiSinFecha(sql, parameters, filtro, alias);
            if (filtro == null)
                return;

            if (filtro.FechaDesde.HasValue)
            {
                sql.Append(" AND " + alias + ".FechaVencimiento >= @KpiFechaDesde");
                parameters.Add(new SqlParameter("@KpiFechaDesde", filtro.FechaDesde.Value.Date));
            }
            if (filtro.FechaHasta.HasValue)
            {
                sql.Append(" AND " + alias + ".FechaVencimiento < DATEADD(DAY, 1, @KpiFechaHasta)");
                parameters.Add(new SqlParameter("@KpiFechaHasta", filtro.FechaHasta.Value.Date));
            }
        }

        private static void AgregarFiltrosKpiSinFecha(
            StringBuilder sql,
            List<SqlParameter> parameters,
            CobranzaFiltro filtro,
            string alias)
        {
            if (filtro == null)
                return;

            if (!string.IsNullOrWhiteSpace(filtro.Cliente))
            {
                sql.Append(" AND " + alias + ".Cliente LIKE @KpiCliente");
                parameters.Add(new SqlParameter("@KpiCliente", "%" + filtro.Cliente.Trim() + "%"));
            }
            if (!string.IsNullOrWhiteSpace(filtro.Identificacion))
            {
                sql.Append(" AND " + alias + ".Identificacion LIKE @KpiIdentificacion");
                parameters.Add(new SqlParameter("@KpiIdentificacion", "%" + filtro.Identificacion.Trim() + "%"));
            }
            if (filtro.ResponsableCobranzaId > 0)
            {
                sql.Append(" AND " + alias + ".ResponsableCobranzaId = @KpiResponsable");
                parameters.Add(new SqlParameter("@KpiResponsable", filtro.ResponsableCobranzaId));
            }
            if (!string.IsNullOrWhiteSpace(filtro.TipoCliente))
            {
                sql.Append(" AND " + alias + ".TipoCliente = @KpiTipoCliente");
                parameters.Add(new SqlParameter("@KpiTipoCliente", filtro.TipoCliente.Trim()));
            }
        }


        public DataTable ObtenerKpisResumen()
        {
            if (!VistaCobranzaDisponible())
                return CrearTablaResumenKpiVacia();

            SincronizarDocumentos();
            return EjecutarTabla(@"
                SELECT 'Total por cobrar' AS Indicador, ISNULL(SUM(SaldoPendiente),0) AS Valor FROM dbo.vw_CobranzaCartera
                UNION ALL
                SELECT 'Cartera vencida', ISNULL(SUM(CASE WHEN DiasMora > 0 THEN SaldoPendiente ELSE 0 END),0) FROM dbo.vw_CobranzaCartera
                UNION ALL
                SELECT 'Promesas activas', COUNT(*) FROM dbo.CobranzaPromesaPago WHERE Activo = 1 AND Estado IN ('PENDIENTE','VIGENTE')
                UNION ALL
                SELECT 'Promesas incumplidas', COUNT(*) FROM dbo.CobranzaPromesaPago WHERE Activo = 1 AND Estado = 'INCUMPLIDA'
                UNION ALL
                SELECT 'Acuerdos activos', COUNT(*) FROM dbo.CobranzaAcuerdoPago WHERE Activo = 1 AND Estado = 'ACTIVO'
                UNION ALL
                SELECT 'Acuerdos incumplidos', COUNT(*) FROM dbo.CobranzaAcuerdoPago WHERE Activo = 1 AND Estado = 'INCUMPLIDO'
                UNION ALL
                SELECT 'Recordatorios pendientes', COUNT(*) FROM dbo.CobranzaRecordatorio WHERE Activo = 1 AND Estado = 'PENDIENTE'
                UNION ALL
                SELECT 'Clientes criticos', COUNT(DISTINCT IdCliente) FROM dbo.vw_CobranzaCartera WHERE NivelPrioridad = 'CRITICO'
            ", null);
        }

        public DataTable ObtenerKpisAntiguedad()
        {
            if (!VistaCobranzaDisponible())
                return new DataTable();

            SincronizarDocumentos();
            return EjecutarTabla(
                "SELECT RangoAntiguedad, SUM(SaldoPendiente) AS SaldoPendiente, COUNT(*) AS TotalDocumentos FROM dbo.vw_CobranzaCartera GROUP BY RangoAntiguedad ORDER BY CASE RangoAntiguedad WHEN 'VIGENTE' THEN 1 WHEN '1-30' THEN 2 WHEN '31-60' THEN 3 WHEN '61-90' THEN 4 ELSE 5 END",
                null);
        }

        public DataTable ObtenerTopClientesCriticos()
        {
            if (!VistaCobranzaDisponible())
                return new DataTable();

            SincronizarDocumentos();
            return EjecutarTabla(
                @"SELECT TOP 20 Cliente, Identificacion, SUM(SaldoPendiente) AS SaldoPendiente, MAX(DiasMora) AS DiasMora, MAX(NivelPrioridad) AS NivelPrioridad
                  FROM dbo.vw_CobranzaCartera
                  GROUP BY Cliente, Identificacion
                  ORDER BY SUM(SaldoPendiente) DESC, MAX(DiasMora) DESC",
                null);
        }

        public DataTable ObtenerGestionesPorCobrador()
        {
            if (!EsquemaCobranzaDisponible())
                return new DataTable();

            return EjecutarTabla(
                @"SELECT
                    ISNULL((SELECT usu_nombre FROM Usuario WHERE usu_secuencial = UsuarioGestion), 'Sin usuario') AS Cobrador,
                    COUNT(*) AS TotalGestiones,
                    SUM(CASE WHEN Resultado = 'PROMESA_REGISTRADA' THEN 1 ELSE 0 END) AS PromesasRegistradas,
                    SUM(CASE WHEN Resultado = 'PAGO_CONFIRMADO' THEN 1 ELSE 0 END) AS PagosConfirmados
                  FROM dbo.CobranzaGestion
                  GROUP BY UsuarioGestion
                  ORDER BY COUNT(*) DESC",
                null);
        }

        public DataTable ObtenerResumenCierreDia(DateTime fecha, int responsableId)
        {
            if (!EsquemaCobranzaDisponible())
                return CrearTablaCierreDiaResumenVacia();

            string sqlPendientes = ObtenerSqlPendientesCierreDia();
            return EjecutarTabla(
                @"SELECT 'Pagos registrados' AS Indicador, CAST(COUNT(*) AS DECIMAL(18,2)) AS Valor, 'NUMERO' AS TipoValor
                  FROM dbo.CobranzaPago p
                  INNER JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                  WHERE CAST(p.FechaPago AS DATE) = @Fecha
                    AND ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                    AND (@ResponsableId = 0 OR doc.ResponsableCobranzaId = @ResponsableId)
                  UNION ALL
                  SELECT 'Monto recuperado del dia', CAST(ISNULL(SUM(p.MontoPagado), 0) AS DECIMAL(18,2)), 'MONEDA'
                  FROM dbo.CobranzaPago p
                  INNER JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                  WHERE CAST(p.FechaPago AS DATE) = @Fecha
                    AND ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                    AND (@ResponsableId = 0 OR doc.ResponsableCobranzaId = @ResponsableId)
                  UNION ALL
                  SELECT 'Promesas creadas', CAST(COUNT(*) AS DECIMAL(18,2)), 'NUMERO'
                  FROM dbo.CobranzaPromesaPago p
                  LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                  WHERE CAST(p.FechaRegistro AS DATE) = @Fecha
                    AND (@ResponsableId = 0 OR ISNULL(doc.ResponsableCobranzaId, p.UsuarioRegistro) = @ResponsableId)
                  UNION ALL
                  SELECT 'Promesas incumplidas', CAST(COUNT(*) AS DECIMAL(18,2)), 'NUMERO'
                  FROM dbo.CobranzaPromesaPago p
                  LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                  WHERE p.Activo = 1
                    AND p.Estado = 'INCUMPLIDA'
                    AND CAST(p.FechaPromesa AS DATE) = @Fecha
                    AND (@ResponsableId = 0 OR ISNULL(doc.ResponsableCobranzaId, p.UsuarioRegistro) = @ResponsableId)
                  UNION ALL
                  SELECT 'Gestiones realizadas', CAST(COUNT(*) AS DECIMAL(18,2)), 'NUMERO'
                  FROM dbo.CobranzaGestion g
                  LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = g.IdDocumentoCartera
                  WHERE CAST(g.FechaGestion AS DATE) = @Fecha
                    AND (@ResponsableId = 0 OR ISNULL(g.UsuarioGestion, doc.ResponsableCobranzaId) = @ResponsableId)
                  UNION ALL
                  SELECT 'Clientes contactados', CAST(COUNT(DISTINCT g.IdCliente) AS DECIMAL(18,2)), 'NUMERO'
                  FROM dbo.CobranzaGestion g
                  LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = g.IdDocumentoCartera
                  WHERE CAST(g.FechaGestion AS DATE) = @Fecha
                    AND g.Resultado NOT IN ('NO_CONTESTA', 'NUMERO_INVALIDO')
                    AND (@ResponsableId = 0 OR ISNULL(g.UsuarioGestion, doc.ResponsableCobranzaId) = @ResponsableId)
                  UNION ALL
                  SELECT 'Pendientes para manana', CAST(COUNT(*) AS DECIMAL(18,2)), 'NUMERO'
                  FROM ("
                    + sqlPendientes +
                  @") pendientes",
                CrearParametros(
                    new SqlParameter("@Fecha", fecha.Date),
                    new SqlParameter("@FechaObjetivo", fecha.Date.AddDays(1)),
                    new SqlParameter("@ResponsableId", responsableId)));
        }

        public DataTable ObtenerPagosCierreDia(DateTime fecha, int responsableId)
        {
            if (!EsquemaPagosCobranzaDisponible())
                return CrearTablaPagosVacia();

            return EjecutarTabla(
                @"SELECT TOP 200
                    p.FechaPago,
                    cli.nombreRazonSocial AS Cliente,
                    doc.NumeroDocumento,
                    p.MontoPagado,
                    p.MetodoPago,
                    p.Referencia,
                    p.Estado,
                    ISNULL(usr.usu_nombre, '') AS UsuarioRegistroNombre
                  FROM dbo.CobranzaPago p
                  INNER JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                  INNER JOIN dbo.CLIENTES cli ON cli.codCliente = p.IdCliente
                  LEFT JOIN dbo.Usuario usr ON usr.usu_secuencial = p.UsuarioRegistro
                  WHERE CAST(p.FechaPago AS DATE) = @Fecha
                    AND ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                    AND (@ResponsableId = 0 OR doc.ResponsableCobranzaId = @ResponsableId)
                  ORDER BY p.FechaPago DESC, p.IdPago DESC",
                CrearParametros(
                    new SqlParameter("@Fecha", fecha.Date),
                    new SqlParameter("@ResponsableId", responsableId)));
        }

        public DataTable ObtenerGestionesCierreDia(DateTime fecha, int responsableId)
        {
            if (!EsquemaCobranzaDisponible())
                return CrearTablaCierreDiaGestionesVacia();

            return EjecutarTabla(
                @"SELECT TOP 300
                    g.FechaGestion,
                    cli.nombreRazonSocial AS Cliente,
                    ISNULL(doc.NumeroDocumento, '') AS NumeroDocumento,
                    g.TipoGestion,
                    g.Resultado,
                    ISNULL(usr.usu_nombre, '') AS UsuarioGestionNombre,
                    g.ProximaFechaGestion,
                    g.Observacion
                  FROM dbo.CobranzaGestion g
                  INNER JOIN dbo.CLIENTES cli ON cli.codCliente = g.IdCliente
                  LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = g.IdDocumentoCartera
                  LEFT JOIN dbo.Usuario usr ON usr.usu_secuencial = g.UsuarioGestion
                  WHERE CAST(g.FechaGestion AS DATE) = @Fecha
                    AND (@ResponsableId = 0 OR ISNULL(g.UsuarioGestion, doc.ResponsableCobranzaId) = @ResponsableId)
                  ORDER BY g.FechaGestion DESC, g.IdGestion DESC",
                CrearParametros(
                    new SqlParameter("@Fecha", fecha.Date),
                    new SqlParameter("@ResponsableId", responsableId)));
        }

        public DataTable ObtenerPendientesCierreDia(DateTime fechaObjetivo, int responsableId)
        {
            if (!EsquemaCobranzaDisponible())
                return CrearTablaCierreDiaPendientesVacia();

            return EjecutarTabla(
                ObtenerSqlPendientesCierreDia() + " ORDER BY FechaCompromiso ASC, Cliente ASC",
                CrearParametros(
                    new SqlParameter("@FechaObjetivo", fechaObjetivo.Date),
                    new SqlParameter("@ResponsableId", responsableId)));
        }

        public DataTable ObtenerHistorialCierreDia(DateTime? fecha, int responsableId)
        {
            if (!EsquemaCierreDiaDisponible())
                return CrearTablaCierreDiaHistorialVacia();

            return EjecutarTabla(
                @"SELECT TOP 90
                    c.IdCierreDia,
                    c.FechaCierre,
                    ISNULL(resp.usu_nombre, 'Todos') AS Responsable,
                    ISNULL(usr.usu_nombre, '') AS UsuarioCierreNombre,
                    c.TotalPagos,
                    c.MontoRecuperado,
                    c.PromesasCreadas,
                    c.PromesasIncumplidas,
                    c.GestionesRealizadas,
                    c.ClientesContactados,
                    c.PendientesManana,
                    c.Observacion,
                    c.FechaRegistro
                  FROM dbo.CobranzaBitacoraDiaria c
                  LEFT JOIN dbo.Usuario resp ON resp.usu_secuencial = c.ResponsableCobranzaId
                  LEFT JOIN dbo.Usuario usr ON usr.usu_secuencial = c.UsuarioCierre
                  WHERE (@Fecha IS NULL OR c.FechaCierre = @Fecha)
                    AND (@ResponsableId = 0 OR c.ResponsableCobranzaId = @ResponsableId)
                  ORDER BY c.FechaCierre DESC, c.IdCierreDia DESC",
                CrearParametros(
                    new SqlParameter("@Fecha", ValorNullable(fecha.HasValue ? (object)fecha.Value.Date : null)),
                    new SqlParameter("@ResponsableId", responsableId)));
        }

        public int GuardarCierreDia(DateTime fecha, int responsableId, int usuarioCierre, string observacion)
        {
            if (!EsquemaCobranzaDisponible())
                throw new InvalidOperationException(ObtenerMensajeEsquema());
            if (!EsquemaCierreDiaDisponible())
                throw new InvalidOperationException(ObtenerMensajeEsquemaCierreDia());

            string sqlPendientes = ObtenerSqlPendientesCierreDia();
            return EjecutarEscalarEntero(
                @"INSERT INTO dbo.CobranzaBitacoraDiaria
                    (FechaCierre, ResponsableCobranzaId, UsuarioCierre, TotalPagos, MontoRecuperado, PromesasCreadas, PromesasIncumplidas, GestionesRealizadas, ClientesContactados, PendientesManana, Observacion, FechaRegistro)
                  SELECT
                    @Fecha,
                    @ResponsableCobranzaId,
                    @UsuarioCierre,
                    (SELECT COUNT(*)
                     FROM dbo.CobranzaPago p
                     INNER JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                     WHERE CAST(p.FechaPago AS DATE) = @Fecha
                       AND ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                       AND (@ResponsableIdFiltro = 0 OR doc.ResponsableCobranzaId = @ResponsableIdFiltro)),
                    (SELECT CAST(ISNULL(SUM(p.MontoPagado), 0) AS DECIMAL(18,2))
                     FROM dbo.CobranzaPago p
                     INNER JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                     WHERE CAST(p.FechaPago AS DATE) = @Fecha
                       AND ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                       AND (@ResponsableIdFiltro = 0 OR doc.ResponsableCobranzaId = @ResponsableIdFiltro)),
                    (SELECT COUNT(*)
                     FROM dbo.CobranzaPromesaPago p
                     LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                     WHERE CAST(p.FechaRegistro AS DATE) = @Fecha
                       AND (@ResponsableIdFiltro = 0 OR ISNULL(doc.ResponsableCobranzaId, p.UsuarioRegistro) = @ResponsableIdFiltro)),
                    (SELECT COUNT(*)
                     FROM dbo.CobranzaPromesaPago p
                     LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                     WHERE p.Activo = 1
                       AND p.Estado = 'INCUMPLIDA'
                       AND CAST(p.FechaPromesa AS DATE) = @Fecha
                       AND (@ResponsableIdFiltro = 0 OR ISNULL(doc.ResponsableCobranzaId, p.UsuarioRegistro) = @ResponsableIdFiltro)),
                    (SELECT COUNT(*)
                     FROM dbo.CobranzaGestion g
                     LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = g.IdDocumentoCartera
                     WHERE CAST(g.FechaGestion AS DATE) = @Fecha
                       AND (@ResponsableIdFiltro = 0 OR ISNULL(g.UsuarioGestion, doc.ResponsableCobranzaId) = @ResponsableIdFiltro)),
                    (SELECT COUNT(DISTINCT g.IdCliente)
                     FROM dbo.CobranzaGestion g
                     LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = g.IdDocumentoCartera
                     WHERE CAST(g.FechaGestion AS DATE) = @Fecha
                       AND g.Resultado NOT IN ('NO_CONTESTA', 'NUMERO_INVALIDO')
                       AND (@ResponsableIdFiltro = 0 OR ISNULL(g.UsuarioGestion, doc.ResponsableCobranzaId) = @ResponsableIdFiltro)),
                    (SELECT COUNT(*) FROM ("
                    + sqlPendientes +
                    @") pendientes),
                    @Observacion,
                    GETDATE();
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                CrearParametros(
                    new SqlParameter("@Fecha", fecha.Date),
                    new SqlParameter("@FechaObjetivo", fecha.Date.AddDays(1)),
                    new SqlParameter("@ResponsableCobranzaId", ValorNullable(responsableId)),
                    new SqlParameter("@ResponsableId", responsableId),
                    new SqlParameter("@ResponsableIdFiltro", responsableId),
                    new SqlParameter("@UsuarioCierre", ValorNullable(usuarioCierre)),
                    new SqlParameter("@Observacion", ValorNullable(observacion))));
        }

        private string ObtenerSqlPendientesCierreDia()
        {
            return @"SELECT
                        'Gestion programada' AS TipoPendiente,
                        cli.nombreRazonSocial AS Cliente,
                        ISNULL(doc.NumeroDocumento, '') AS NumeroDocumento,
                        g.ProximaFechaGestion AS FechaCompromiso,
                        ISNULL(usr.usu_nombre, '') AS Responsable,
                        g.Resultado AS Estado,
                        ISNULL(g.Observacion, '') AS Observacion
                    FROM dbo.CobranzaGestion g
                    INNER JOIN dbo.CLIENTES cli ON cli.codCliente = g.IdCliente
                    LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = g.IdDocumentoCartera
                    LEFT JOIN dbo.Usuario usr ON usr.usu_secuencial = ISNULL(g.UsuarioGestion, doc.ResponsableCobranzaId)
                    WHERE g.ProximaFechaGestion IS NOT NULL
                      AND CAST(g.ProximaFechaGestion AS DATE) = @FechaObjetivo
                      AND (@ResponsableId = 0 OR ISNULL(g.UsuarioGestion, doc.ResponsableCobranzaId) = @ResponsableId)
                    UNION ALL
                    SELECT
                        'Recordatorio' AS TipoPendiente,
                        cli.nombreRazonSocial AS Cliente,
                        ISNULL(doc.NumeroDocumento, '') AS NumeroDocumento,
                        r.FechaRecordatorio AS FechaCompromiso,
                        ISNULL(usr.usu_nombre, '') AS Responsable,
                        r.Estado AS Estado,
                        ISNULL(r.Asunto, '') AS Observacion
                    FROM dbo.CobranzaRecordatorio r
                    INNER JOIN dbo.CLIENTES cli ON cli.codCliente = r.IdCliente
                    LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = r.IdDocumentoCartera
                    LEFT JOIN dbo.Usuario usr ON usr.usu_secuencial = ISNULL(r.UsuarioAsignado, doc.ResponsableCobranzaId)
                    WHERE r.Activo = 1
                      AND r.Estado = 'PENDIENTE'
                      AND CAST(r.FechaRecordatorio AS DATE) = @FechaObjetivo
                      AND (@ResponsableId = 0 OR ISNULL(r.UsuarioAsignado, doc.ResponsableCobranzaId) = @ResponsableId)
                    UNION ALL
                    SELECT
                        'Promesa de pago' AS TipoPendiente,
                        cli.nombreRazonSocial AS Cliente,
                        ISNULL(doc.NumeroDocumento, '') AS NumeroDocumento,
                        CAST(p.FechaPromesa AS DATETIME) AS FechaCompromiso,
                        ISNULL(usr.usu_nombre, '') AS Responsable,
                        p.Estado AS Estado,
                        ISNULL(p.Observacion, '') AS Observacion
                    FROM dbo.CobranzaPromesaPago p
                    INNER JOIN dbo.CLIENTES cli ON cli.codCliente = p.IdCliente
                    LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                    LEFT JOIN dbo.Usuario usr ON usr.usu_secuencial = ISNULL(doc.ResponsableCobranzaId, p.UsuarioRegistro)
                    WHERE p.Activo = 1
                      AND p.Estado IN ('PENDIENTE', 'VIGENTE')
                      AND CAST(p.FechaPromesa AS DATE) = @FechaObjetivo
                      AND (@ResponsableId = 0 OR ISNULL(doc.ResponsableCobranzaId, p.UsuarioRegistro) = @ResponsableId)
                    UNION ALL
                    SELECT
                        'Cuota de acuerdo' AS TipoPendiente,
                        cli.nombreRazonSocial AS Cliente,
                        ISNULL(doc.NumeroDocumento, '') AS NumeroDocumento,
                        CAST(c.FechaVencimiento AS DATETIME) AS FechaCompromiso,
                        ISNULL(usr.usu_nombre, '') AS Responsable,
                        c.Estado AS Estado,
                        CONCAT('Cuota ', c.NumeroCuota, ' por ', CONVERT(NVARCHAR(30), c.MontoCuota)) AS Observacion
                    FROM dbo.CobranzaAcuerdoPagoCuota c
                    INNER JOIN dbo.CobranzaAcuerdoPago a ON a.IdAcuerdo = c.IdAcuerdo
                    INNER JOIN dbo.CLIENTES cli ON cli.codCliente = a.IdCliente
                    LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = a.IdDocumentoCartera
                    LEFT JOIN dbo.Usuario usr ON usr.usu_secuencial = doc.ResponsableCobranzaId
                    WHERE a.Activo = 1
                      AND a.Estado = 'ACTIVO'
                      AND c.Estado = 'PENDIENTE'
                      AND CAST(c.FechaVencimiento AS DATE) = @FechaObjetivo
                      AND (@ResponsableId = 0 OR doc.ResponsableCobranzaId = @ResponsableId)";
        }

        public DataTable ObtenerEstadoCuenta(int idCliente)
        {
            return ObtenerEstadoCuenta(idCliente, false);
        }

        public DataTable ObtenerEstadoCuenta(int idCliente, bool incluirPagados)
        {
            return ObtenerEstadoCuentaInterno(idCliente, incluirPagados, 0);
        }

        internal DataTable ObtenerEstadoCuentaDocumento(int idCliente, int idDocumentoCartera)
        {
            if (idCliente <= 0 || idDocumentoCartera <= 0)
                return new DataTable();

            return ObtenerEstadoCuentaInterno(idCliente, false, idDocumentoCartera);
        }

        private DataTable ObtenerEstadoCuentaInterno(int idCliente, bool incluirPagados, int idDocumentoCartera)
        {
            if (idCliente <= 0)
                return new DataTable();

            if (VistaCobranzaDisponible())
            {
                SincronizarDocumentos();

                bool tieneDetalleCondonacion = ExisteObjeto("dbo.GTLiquidacionDevolucionDetalleDeuda", "U")
                    && ExisteObjeto("dbo.GTLiquidacionDevolucion", "U");

                string joinCondonacion = tieneDetalleCondonacion
                    ? @"LEFT JOIN (
                            SELECT detalle.IdDocumentoCartera,
                                   SUM(ISNULL(detalle.MontoCondonado, 0)) AS MontoCondonado
                            FROM dbo.GTLiquidacionDevolucionDetalleDeuda detalle
                            INNER JOIN dbo.GTLiquidacionDevolucion liquidacion
                                    ON liquidacion.Id = detalle.LiquidacionId
                            WHERE liquidacion.Estado = 'PAGADA'
                            GROUP BY detalle.IdDocumentoCartera
                        ) condonacion ON condonacion.IdDocumentoCartera = documento.IdDocumentoCartera"
                    : string.Empty;

                string selectCondonacion = tieneDetalleCondonacion
                    ? "CAST(ISNULL(condonacion.MontoCondonado, 0) AS DECIMAL(18, 2)) AS MontoCondonado,"
                    : "CAST(0 AS DECIMAL(18, 2)) AS MontoCondonado,";

                string filtroEstadoDocumentos = idDocumentoCartera > 0
                    ? "documento.IdDocumentoCartera = @IdDocumentoCartera AND documento.SaldoPendiente > 0"
                    : (incluirPagados
                    ? @"(
                            (documento.Activo = 1 AND documento.SaldoPendiente > 0)
                            OR (
                                documento.SaldoPendiente <= 0
                                AND UPPER(LTRIM(RTRIM(ISNULL(documento.EstadoCobranza, '')))) = 'COBRADO_TOTAL'
                                AND (
                                    clienteServicio.sec IS NULL
                                    OR (
                                        UPPER(LTRIM(RTRIM(ISNULL(clienteServicio.estado, '')))) NOT IN ('ELIMINADO', 'COTIZACION')
                                        AND UPPER(LTRIM(RTRIM(ISNULL(clienteServicio.estadoEliminado, 'NO')))) <> 'SI'
                                    )
                                )
                            )
                        )"
                    : "documento.Activo = 1 AND documento.SaldoPendiente > 0");

                string sql = @"SELECT
                        documento.IdDocumentoCartera,
                        documento.IdCliente,
                        cli.nombreRazonSocial AS Cliente,
                        cli.numeroIdentificacion AS Identificacion,
                        documento.NumeroDocumento,
                        documento.FechaEmision,
                        documento.FechaVencimiento,
                        ISNULL(NULLIF(LTRIM(RTRIM(servicio.descripcion)), ''), 'Servicio sin registrar') AS Servicio,
                        COALESCE(
                            NULLIF(LTRIM(RTRIM(clienteServicio.Detalle)), ''),
                            NULLIF(LTRIM(RTRIM(clienteServicio.Especificaciones)), ''),
                            NULLIF(LTRIM(RTRIM(clienteServicio.observacion)), ''),
                            NULLIF(LTRIM(RTRIM(documento.ObservacionGeneral)), ''),
                            '') AS Detalle,
                        CAST(ISNULL(documento.MontoOriginal, 0) AS DECIMAL(18, 2)) AS MontoOriginal,
                        CAST(ISNULL(documento.MontoPagado, 0) AS DECIMAL(18, 2)) AS MontoPagado,
                        CAST(ISNULL(clienteServicio.anticipo, 0) AS DECIMAL(18, 2)) AS Anticipo,
                        " + selectCondonacion + @"
                        CAST(ISNULL(documento.SaldoPendiente, 0) AS DECIMAL(18, 2)) AS SaldoPendiente,
                        documento.EstadoCobranza,
                        CASE
                            WHEN ISNULL(documento.SaldoPendiente, 0) <= 0 THEN 0
                            WHEN documento.FechaVencimiento IS NULL OR documento.FechaVencimiento > CAST(GETDATE() AS DATE) THEN 0
                            ELSE DATEDIFF(DAY, documento.FechaVencimiento, CAST(GETDATE() AS DATE))
                        END AS DiasMora,
                        ISNULL(cartera.NivelPrioridad, CASE WHEN ISNULL(documento.SaldoPendiente, 0) <= 0 THEN 'AL_DIA' ELSE 'BAJO' END) AS NivelPrioridad
                      FROM dbo.CobranzaDocumento documento
                      INNER JOIN dbo.CLIENTES cli
                              ON cli.codCliente = documento.IdCliente
                      LEFT JOIN dbo.vw_CobranzaCartera cartera
                             ON cartera.IdDocumentoCartera = documento.IdDocumentoCartera
                      LEFT JOIN dbo.GTCLIENTESSERVICIOS clienteServicio
                             ON clienteServicio.sec = documento.IdOrigen
                            AND documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                      LEFT JOIN dbo.GTSERVICIOS servicio
                             ON servicio.idServicio = clienteServicio.idServicio
                      " + joinCondonacion + @"
                      WHERE documento.IdCliente = @IdCliente
                        AND " + filtroEstadoDocumentos + @"
                      ORDER BY CASE WHEN ISNULL(documento.SaldoPendiente, 0) > 0 THEN 0 ELSE 1 END,
                               documento.FechaVencimiento,
                               documento.NumeroDocumento";

                return EjecutarTabla(sql, CrearParametros(
                    new SqlParameter("@IdCliente", idCliente),
                    new SqlParameter("@IdDocumentoCartera", idDocumentoCartera)));
            }

            return ObtenerDocumentosCliente(idCliente);
        }

        private static void AplicarSaldosPendientesReales(DataTable documentos)
        {
            if (documentos == null
                || !documentos.Columns.Contains("SaldoPendiente")
                || !documentos.Columns.Contains("SaldoPendienteReal"))
                return;

            foreach (DataRow documento in documentos.Rows)
                documento["SaldoPendiente"] = documento["SaldoPendienteReal"] == DBNull.Value
                    ? 0m
                    : Convert.ToDecimal(documento["SaldoPendienteReal"]);

            documentos.Columns.Remove("SaldoPendienteReal");
        }

        public DataTable ObtenerConfiguracionRecordatorios()
        {
            if (!EsquemaRecordatoriosAutomaticosDisponible())
                return new DataTable();

            return EjecutarTabla(
                @"SELECT IdConfiguracion, CodigoRegla, Descripcion, DiasReferencia, HoraRecordatorio, Prioridad, Activo
                  FROM dbo.CobranzaConfiguracionRecordatorio
                  ORDER BY CodigoRegla",
                null);
        }

        public DataTable ObtenerPlantillasRecordatorio()
        {
            if (!EsquemaRecordatoriosAutomaticosDisponible())
                return new DataTable();

            return EjecutarTabla(
                @"SELECT IdPlantilla, CodigoPlantilla, TipoPlantilla, Asunto, Cuerpo, Activo, FechaCreacion
                  FROM dbo.CobranzaPlantillaCorreo
                  ORDER BY CodigoPlantilla",
                null);
        }

        public void GuardarConfiguracionRecordatorio(string codigoRegla, string descripcion, int diasReferencia, TimeSpan? hora, string prioridad, bool activo, int usuarioId)
        {
            if (!EsquemaRecordatoriosAutomaticosDisponible())
                throw new InvalidOperationException(ObtenerMensajeEsquemaRecordatoriosAutomaticos());
            if (string.IsNullOrWhiteSpace(codigoRegla) || string.IsNullOrWhiteSpace(descripcion))
                throw new InvalidOperationException("Seleccione una regla e ingrese su descripcion.");
            if (diasReferencia < 0)
                throw new InvalidOperationException("Los dias de referencia no pueden ser negativos.");

            int afectados = EjecutarNonQuery(
                @"UPDATE dbo.CobranzaConfiguracionRecordatorio
                  SET Descripcion = @Descripcion,
                      DiasReferencia = @DiasReferencia,
                      HoraRecordatorio = @HoraRecordatorio,
                      Prioridad = @Prioridad,
                      Activo = @Activo,
                      UsuarioConfigura = @UsuarioConfigura,
                      FechaRegistro = GETDATE()
                  WHERE CodigoRegla = @CodigoRegla",
                CrearParametros(
                    new SqlParameter("@CodigoRegla", codigoRegla.Trim().ToUpperInvariant()),
                    new SqlParameter("@Descripcion", descripcion.Trim()),
                    new SqlParameter("@DiasReferencia", diasReferencia),
                    new SqlParameter("@HoraRecordatorio", ValorNullable(hora)),
                    new SqlParameter("@Prioridad", NullIfEmpty(prioridad)),
                    new SqlParameter("@Activo", activo),
                    new SqlParameter("@UsuarioConfigura", ValorNullable(usuarioId))));

            if (afectados == 0)
                throw new InvalidOperationException("La regla seleccionada no existe en la configuracion de cobranza.");

            HttpRuntime.Cache.Remove(AutoReminderCacheKey);
            RegistrarBitacora("CobranzaConfiguracionRecordatorio", 0, "ACTUALIZAR", codigoRegla, prioridad, usuarioId, descripcion);
        }

        public void GuardarPlantillaRecordatorio(string codigoPlantilla, string asunto, string cuerpo, bool activo, int usuarioId)
        {
            if (!EsquemaRecordatoriosAutomaticosDisponible())
                throw new InvalidOperationException(ObtenerMensajeEsquemaRecordatoriosAutomaticos());
            if (string.IsNullOrWhiteSpace(codigoPlantilla) || string.IsNullOrWhiteSpace(asunto) || string.IsNullOrWhiteSpace(cuerpo))
                throw new InvalidOperationException("Seleccione una plantilla e ingrese asunto y contenido.");

            int afectados = EjecutarNonQuery(
                @"UPDATE dbo.CobranzaPlantillaCorreo
                  SET Asunto = @Asunto,
                      Cuerpo = @Cuerpo,
                      Activo = @Activo
                  WHERE CodigoPlantilla = @CodigoPlantilla",
                CrearParametros(
                    new SqlParameter("@CodigoPlantilla", codigoPlantilla.Trim().ToUpperInvariant()),
                    new SqlParameter("@Asunto", asunto.Trim()),
                    new SqlParameter("@Cuerpo", cuerpo.Trim()),
                    new SqlParameter("@Activo", activo)));

            if (afectados == 0)
                throw new InvalidOperationException("La plantilla seleccionada no existe en la configuracion de cobranza.");

            RegistrarBitacora("CobranzaPlantillaCorreo", 0, "ACTUALIZAR", codigoPlantilla, activo ? "ACTIVA" : "INACTIVA", usuarioId, asunto);
        }

        public DataTable ObtenerAlertasCriticas(int responsableId)
        {
            if (!EsquemaRecordatoriosAutomaticosDisponible())
                return CrearTablaRecordatoriosVacia();

            return EjecutarTabla(
                @"SELECT
                    r.IdRecordatorio,
                    r.IdCliente,
                    r.IdDocumentoCartera,
                    ISNULL(cli.nombreRazonSocial, '') AS Cliente,
                    ISNULL(doc.NumeroDocumento, '') AS NumeroDocumento,
                    r.FechaRecordatorio,
                    r.Asunto,
                    r.Descripcion,
                    r.Estado,
                    r.UsuarioAsignado,
                    ISNULL((SELECT usu_nombre FROM Usuario WHERE usu_secuencial = r.UsuarioAsignado), '') AS Responsable,
                    r.FechaRegistro,
                    r.EsAutomatico,
                    ISNULL(r.CodigoRegla, '') AS CodigoRegla,
                    ISNULL(r.Prioridad, '') AS Prioridad,
                    ISNULL(r.EntidadOrigen, '') AS EntidadOrigen,
                    ISNULL(r.IdEntidadOrigen, 0) AS IdEntidadOrigen
                  FROM dbo.CobranzaRecordatorio r
                  LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = r.IdDocumentoCartera
                  LEFT JOIN dbo.CLIENTES cli ON cli.codCliente = r.IdCliente
                  WHERE r.Activo = 1
                    AND r.EsAutomatico = 1
                    AND r.Estado = 'PENDIENTE'
                    AND (@ResponsableId = 0 OR r.UsuarioAsignado = @ResponsableId)
                    AND ISNULL(r.Prioridad, '') IN ('CRITICA', 'ALTA')
                  ORDER BY
                    CASE ISNULL(r.Prioridad, '')
                        WHEN 'CRITICA' THEN 1
                        WHEN 'ALTA' THEN 2
                        ELSE 3
                    END,
                    r.FechaRecordatorio ASC,
                    r.IdRecordatorio DESC",
                CrearParametros(new SqlParameter("@ResponsableId", responsableId)));
        }

        public int GenerarRecordatoriosAutomaticos(int usuarioSistema)
        {
            if (!EsquemaCobranzaDisponible() || !EsquemaRecordatoriosAutomaticosDisponible())
                return 0;

            HttpContext currentContext = HttpContext.Current;
            if (currentContext != null && currentContext.Items[AutoReminderRequestKey] != null)
                return 0;

            DateTime ahora = DateTime.UtcNow;
            object ultimoValor = HttpRuntime.Cache[AutoReminderCacheKey];
            DateTime ultimo;
            if (ultimoValor != null && DateTime.TryParse(Convert.ToString(ultimoValor), out ultimo))
            {
                if ((ahora - ultimo).TotalMinutes < 5)
                {
                    if (currentContext != null)
                        currentContext.Items[AutoReminderRequestKey] = true;
                    return 0;
                }
            }

            ValidarEsquema();
            lock (AutoReminderLock)
            {
                ultimoValor = HttpRuntime.Cache[AutoReminderCacheKey];
                if (ultimoValor != null && DateTime.TryParse(Convert.ToString(ultimoValor), out ultimo))
                {
                    if ((DateTime.UtcNow - ultimo).TotalMinutes < 5)
                    {
                        if (currentContext != null)
                            currentContext.Items[AutoReminderRequestKey] = true;
                        return 0;
                    }
                }

                SincronizarDocumentos();

                int generados = 0;
                MarcarPromesasIncumplidas(usuarioSistema);
                MarcarAcuerdosIncumplidos(usuarioSistema);

                DataTable configuraciones = ObtenerConfiguracionRecordatorios();
                if (configuraciones.Rows.Count == 0)
                    return generados;

                foreach (DataRow config in configuraciones.Rows)
                {
                    if (Convert.ToString(config["Activo"]) == "False")
                        continue;

                    string codigoRegla = Convert.ToString(config["CodigoRegla"]).Trim().ToUpperInvariant();
                    int diasReferencia = config["DiasReferencia"] == DBNull.Value ? 0 : Convert.ToInt32(config["DiasReferencia"]);
                    TimeSpan? hora = LeerHora(config["HoraRecordatorio"]);
                    string prioridad = Convert.ToString(config["Prioridad"]).Trim().ToUpperInvariant();
                    PlantillaRecordatorio plantilla = ObtenerPlantillaRecordatorio(codigoRegla);

                    switch (codigoRegla)
                    {
                        case "PROMESA_HOY":
                            generados += GenerarAlertasPromesaHoy(usuarioSistema, diasReferencia, prioridad, hora, plantilla);
                            break;
                        case "PROMESA_INCUMPLIDA":
                            generados += GenerarAlertasPromesaIncumplida(usuarioSistema, prioridad, hora, plantilla);
                            break;
                        case "FACTURA_PROXIMA":
                            generados += GenerarAlertasFacturaProxima(usuarioSistema, diasReferencia, prioridad, hora, plantilla);
                            break;
                        case "SIN_GESTION":
                            generados += GenerarAlertasSinGestion(usuarioSistema, diasReferencia, prioridad, hora, plantilla);
                            break;
                        case "ACUERDO_PROXIMO":
                            generados += GenerarAlertasAcuerdoProximo(usuarioSistema, diasReferencia, prioridad, hora, plantilla);
                            break;
                    }
                }

                HttpRuntime.Cache.Insert(AutoReminderCacheKey, DateTime.UtcNow.ToString("o"));
                if (currentContext != null)
                    currentContext.Items[AutoReminderRequestKey] = true;
                return generados;
            }
        }

        public int MarcarPromesasIncumplidas(int usuarioSistema)
        {
            if (!EsquemaCobranzaDisponible())
                return 0;

            string sqlPromesas = EsquemaPagosCobranzaDisponible()
                ? @"SELECT
                        p.IdPromesa,
                        p.IdDocumentoCartera,
                        p.IdCliente,
                        p.MontoPrometido,
                        p.FechaPromesa,
                        ISNULL(doc.SaldoPendiente, 0) AS SaldoPendiente,
                        ISNULL(pagos.TotalPagado, 0) AS TotalPagado
                      FROM dbo.CobranzaPromesaPago p
                      LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                      OUTER APPLY
                      (
                          SELECT SUM(cp.MontoPagado) AS TotalPagado
                          FROM dbo.CobranzaPago cp
                          WHERE cp.IdDocumentoCartera = p.IdDocumentoCartera
                            AND CAST(cp.FechaPago AS DATE) >= CAST(p.FechaPromesa AS DATE)
                            AND CAST(cp.FechaPago AS DATE) <= CAST(GETDATE() AS DATE)
                            AND ISNULL(cp.Estado, '') <> 'ANULADO'
                      ) pagos
                      WHERE p.Activo = 1
                        AND p.Estado IN ('PENDIENTE', 'VIGENTE')
                        AND CAST(p.FechaPromesa AS DATE) < CAST(GETDATE() AS DATE)"
                : @"SELECT
                        p.IdPromesa,
                        p.IdDocumentoCartera,
                        p.IdCliente,
                        p.MontoPrometido,
                        p.FechaPromesa,
                        ISNULL(doc.SaldoPendiente, 0) AS SaldoPendiente,
                        CAST(0 AS DECIMAL(18,2)) AS TotalPagado
                      FROM dbo.CobranzaPromesaPago p
                      LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                      WHERE p.Activo = 1
                        AND p.Estado IN ('PENDIENTE', 'VIGENTE')
                        AND CAST(p.FechaPromesa AS DATE) < CAST(GETDATE() AS DATE)";

            DataTable promesas = EjecutarTabla(sqlPromesas, null);

            int actualizados = 0;
            foreach (DataRow row in promesas.Rows)
            {
                decimal montoPrometido = row["MontoPrometido"] == DBNull.Value ? 0m : Convert.ToDecimal(row["MontoPrometido"]);
                decimal saldoPendiente = row["SaldoPendiente"] == DBNull.Value ? 0m : Convert.ToDecimal(row["SaldoPendiente"]);
                decimal totalPagado = row["TotalPagado"] == DBNull.Value ? 0m : Convert.ToDecimal(row["TotalPagado"]);
                if (saldoPendiente <= 0 || totalPagado >= montoPrometido)
                    continue;

                int idPromesa = Convert.ToInt32(row["IdPromesa"]);
                ActualizarEstadoPromesa(idPromesa, "INCUMPLIDA", "Marcada automaticamente por vencimiento sin pago suficiente.", usuarioSistema);

                int idDocumento = row["IdDocumentoCartera"] == DBNull.Value ? 0 : Convert.ToInt32(row["IdDocumentoCartera"]);
                if (idDocumento > 0)
                {
                    EjecutarNonQuery(
                        @"UPDATE dbo.CobranzaDocumento
                          SET EstadoCobranza = 'PROMESA_INCUMPLIDA',
                              FechaActualizacion = GETDATE(),
                              UsuarioActualizacion = @UsuarioActualizacion
                          WHERE IdDocumentoCartera = @IdDocumentoCartera",
                        CrearParametros(
                            new SqlParameter("@UsuarioActualizacion", ValorNullable(usuarioSistema)),
                            new SqlParameter("@IdDocumentoCartera", idDocumento)));
                }

                actualizados++;
            }

            return actualizados;
        }

        public int MarcarAcuerdosIncumplidos(int usuarioSistema)
        {
            if (!EsquemaCobranzaDisponible())
                return 0;

            DataTable acuerdos = EjecutarTabla(
                @"SELECT DISTINCT a.IdAcuerdo, a.IdDocumentoCartera
                  FROM dbo.CobranzaAcuerdoPago a
                  INNER JOIN dbo.CobranzaAcuerdoPagoCuota c ON c.IdAcuerdo = a.IdAcuerdo
                  WHERE a.Activo = 1
                    AND a.Estado = 'ACTIVO'
                    AND c.Estado IN ('PENDIENTE', 'INCUMPLIDA')
                    AND c.FechaVencimiento < CAST(GETDATE() AS DATE)
                    AND ISNULL(c.PagoRecibido, 0) < ISNULL(c.MontoCuota, 0)", null);

            foreach (DataRow row in acuerdos.Rows)
            {
                int idAcuerdo = Convert.ToInt32(row["IdAcuerdo"]);
                EjecutarNonQuery(
                    @"UPDATE dbo.CobranzaAcuerdoPagoCuota
                      SET Estado = 'INCUMPLIDA'
                      WHERE IdAcuerdo = @IdAcuerdo
                        AND FechaVencimiento < CAST(GETDATE() AS DATE)
                        AND ISNULL(PagoRecibido, 0) < ISNULL(MontoCuota, 0);

                      UPDATE dbo.CobranzaAcuerdoPago
                      SET Estado = 'INCUMPLIDO'
                      WHERE IdAcuerdo = @IdAcuerdo AND Activo = 1;

                      UPDATE dbo.CobranzaDocumento
                      SET EstadoCobranza = 'ACUERDO_INCUMPLIDO',
                          FechaActualizacion = GETDATE(),
                          UsuarioActualizacion = @UsuarioId
                      WHERE IdDocumentoCartera = @IdDocumentoCartera
                        AND SaldoPendiente > 0;",
                    CrearParametros(
                        new SqlParameter("@IdAcuerdo", idAcuerdo),
                        new SqlParameter("@IdDocumentoCartera", ValorNullable(row["IdDocumentoCartera"])),
                        new SqlParameter("@UsuarioId", ValorNullable(usuarioSistema))));

                RegistrarBitacora("CobranzaAcuerdoPago", idAcuerdo, "INCUMPLIMIENTO_AUTOMATICO", "ACTIVO", "INCUMPLIDO", usuarioSistema,
                    "Cuota vencida con saldo pendiente.");
            }

            return acuerdos.Rows.Count;
        }

        public DataTable ObtenerPagosPorDocumento(int idDocumentoCartera)
        {
            if (!EsquemaPagosCobranzaDisponible() || idDocumentoCartera <= 0)
                return CrearTablaPagosVacia();

            return EjecutarTabla(
                @"SELECT
                    p.IdPago,
                    p.IdDocumentoCartera,
                    p.IdCliente,
                    cli.nombreRazonSocial AS Cliente,
                    doc.NumeroDocumento,
                    p.FechaPago,
                    p.MontoPagado,
                    p.MetodoPago,
                    p.Referencia,
                    p.Observacion,
                    p.Estado,
                    p.FechaRegistro,
                    ISNULL(usr.usu_nombre, '') AS UsuarioRegistroNombre,
                    comp.RutaArchivo
                  FROM dbo.CobranzaPago p
                  INNER JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                  INNER JOIN dbo.CLIENTES cli ON cli.codCliente = p.IdCliente
                  LEFT JOIN dbo.Usuario usr ON usr.usu_secuencial = p.UsuarioRegistro
                  OUTER APPLY
                  (
                      SELECT TOP 1 RutaArchivo
                      FROM dbo.CobranzaComprobante c
                      WHERE c.IdPago = p.IdPago
                      ORDER BY c.FechaCarga DESC, c.IdComprobante DESC
                  ) comp
                  WHERE (@IdDocumentoCartera = 0 OR p.IdDocumentoCartera = @IdDocumentoCartera)
                  ORDER BY p.FechaPago DESC, p.IdPago DESC",
                CrearParametros(new SqlParameter("@IdDocumentoCartera", idDocumentoCartera)));
        }

        public DataTable ObtenerPagosPorPeriodo(DateTime? fechaDesde, DateTime? fechaHasta, int idCliente)
        {
            if (!EsquemaPagosCobranzaDisponible())
                return CrearTablaPagosVacia();

            return EjecutarTabla(
                @"SELECT
                    p.IdPago,
                    p.IdDocumentoCartera,
                    p.IdCliente,
                    cli.nombreRazonSocial AS Cliente,
                    doc.NumeroDocumento,
                    p.FechaPago,
                    p.MontoPagado,
                    p.MetodoPago,
                    p.Referencia,
                    p.Observacion,
                    p.Estado,
                    p.FechaRegistro,
                    ISNULL(usr.usu_nombre, '') AS UsuarioRegistroNombre
                  FROM dbo.CobranzaPago p
                  INNER JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                  INNER JOIN dbo.CLIENTES cli ON cli.codCliente = p.IdCliente
                  LEFT JOIN dbo.Usuario usr ON usr.usu_secuencial = p.UsuarioRegistro
                  WHERE (@IdCliente = 0 OR p.IdCliente = @IdCliente)
                    AND (@FechaDesde IS NULL OR CAST(p.FechaPago AS DATE) >= @FechaDesde)
                    AND (@FechaHasta IS NULL OR CAST(p.FechaPago AS DATE) <= @FechaHasta)
                  ORDER BY p.FechaPago DESC, p.IdPago DESC",
                CrearParametros(
                    new SqlParameter("@IdCliente", idCliente),
                    new SqlParameter("@FechaDesde", ValorNullable(fechaDesde)),
                    new SqlParameter("@FechaHasta", ValorNullable(fechaHasta))));
        }

        public DataTable ObtenerReporteCobranza(CobranzaReporteFiltro filtro)
        {
            ValidarEsquema();
            SincronizarDocumentos();
            if (filtro == null)
                filtro = new CobranzaReporteFiltro();

            string tipo = (filtro.TipoReporte ?? "PENDIENTES").Trim().ToUpperInvariant();
            string sql;
            switch (tipo)
            {
                case "ANTIGUEDAD":
                    sql = @"SELECT RangoAntiguedad AS Rango, COUNT(*) AS Documentos, SUM(SaldoPendiente) AS SaldoPendiente
                            FROM dbo.vw_CobranzaCartera
                            WHERE (@IdCliente = 0 OR IdCliente = @IdCliente)
                              AND (@ResponsableId = 0 OR ResponsableCobranzaId = @ResponsableId)
                              AND (@FechaDesde IS NULL OR FechaVencimiento >= @FechaDesde)
                              AND (@FechaHasta IS NULL OR FechaVencimiento < DATEADD(DAY, 1, @FechaHasta))
                            GROUP BY RangoAntiguedad
                            ORDER BY CASE RangoAntiguedad WHEN 'VIGENTE' THEN 1 WHEN '1-30' THEN 2 WHEN '31-60' THEN 3 WHEN '61-90' THEN 4 ELSE 5 END";
                    break;
                case "PAGOS":
                    sql = @"SELECT p.FechaPago, cli.nombreRazonSocial AS Cliente, d.NumeroDocumento, p.MontoPagado,
                                   p.MetodoPago, p.Referencia, ISNULL(u.usu_nombre, '') AS Responsable, p.Estado
                            FROM dbo.CobranzaPago p
                            INNER JOIN dbo.CobranzaDocumento d ON d.IdDocumentoCartera = p.IdDocumentoCartera
                            INNER JOIN dbo.CLIENTES cli ON cli.codCliente = p.IdCliente
                            LEFT JOIN dbo.Usuario u ON u.usu_secuencial = p.UsuarioRegistro
                            WHERE (@IdCliente = 0 OR p.IdCliente = @IdCliente)
                              AND (@ResponsableId = 0 OR p.UsuarioRegistro = @ResponsableId)
                              AND (@FechaDesde IS NULL OR p.FechaPago >= @FechaDesde)
                              AND (@FechaHasta IS NULL OR p.FechaPago < DATEADD(DAY, 1, @FechaHasta))
                            ORDER BY p.FechaPago DESC";
                    break;
                case "RECUPERACION":
                    sql = @"WITH Recuperacion AS
                            (
                                SELECT CONVERT(CHAR(7), p.FechaPago, 120) AS Periodo,
                                       COUNT(*) AS Pagos,
                                       SUM(CASE WHEN p.Estado <> 'ANULADO' THEN p.MontoPagado ELSE 0 END) AS MontoRecuperado
                                FROM dbo.CobranzaPago p
                                WHERE (@IdCliente = 0 OR p.IdCliente = @IdCliente)
                                  AND (@ResponsableId = 0 OR p.UsuarioRegistro = @ResponsableId)
                                  AND (@FechaDesde IS NULL OR p.FechaPago >= DATEADD(MONTH, -1, @FechaDesde))
                                  AND (@FechaHasta IS NULL OR p.FechaPago < DATEADD(DAY, 1, @FechaHasta))
                                GROUP BY CONVERT(CHAR(7), p.FechaPago, 120)
                            )
                            SELECT actual.Periodo,
                                   actual.Pagos,
                                   actual.MontoRecuperado,
                                   ISNULL(anterior.MontoRecuperado, 0) AS MontoPeriodoAnterior,
                                   CASE WHEN ISNULL(anterior.MontoRecuperado, 0) = 0 THEN NULL
                                        ELSE CAST(((actual.MontoRecuperado - anterior.MontoRecuperado) * 100.0) / anterior.MontoRecuperado AS DECIMAL(18,2))
                                   END AS VariacionPorcentaje
                            FROM Recuperacion actual
                            OUTER APPLY
                            (
                                SELECT TOP 1 previo.MontoRecuperado
                                FROM Recuperacion previo
                                WHERE previo.Periodo < actual.Periodo
                                ORDER BY previo.Periodo DESC
                            ) anterior
                            WHERE (@FechaDesde IS NULL OR actual.Periodo >= CONVERT(CHAR(7), @FechaDesde, 120))
                              AND (@FechaHasta IS NULL OR actual.Periodo <= CONVERT(CHAR(7), @FechaHasta, 120))
                            ORDER BY actual.Periodo DESC";
                    break;
                case "PROMESAS":
                    sql = @"SELECT p.FechaPromesa, cli.nombreRazonSocial AS Cliente, d.NumeroDocumento, p.MontoPrometido,
                                   p.Estado, p.Observacion, ISNULL(u.usu_nombre, '') AS Responsable, p.FechaRegistro
                            FROM dbo.CobranzaPromesaPago p
                            INNER JOIN dbo.CLIENTES cli ON cli.codCliente = p.IdCliente
                            LEFT JOIN dbo.CobranzaDocumento d ON d.IdDocumentoCartera = p.IdDocumentoCartera
                            LEFT JOIN dbo.Usuario u ON u.usu_secuencial = p.UsuarioRegistro
                            WHERE (@IdCliente = 0 OR p.IdCliente = @IdCliente)
                              AND (@ResponsableId = 0 OR p.UsuarioRegistro = @ResponsableId)
                              AND (@Estado = '' OR p.Estado = @Estado)
                              AND (@FechaDesde IS NULL OR p.FechaPromesa >= @FechaDesde)
                              AND (@FechaHasta IS NULL OR p.FechaPromesa < DATEADD(DAY, 1, @FechaHasta))
                            ORDER BY p.FechaPromesa DESC";
                    break;
                case "GESTIONES":
                    sql = @"SELECT g.FechaGestion, cli.nombreRazonSocial AS Cliente, d.NumeroDocumento, g.TipoGestion,
                                   g.Resultado, g.Observacion, g.ProximaFechaGestion, ISNULL(u.usu_nombre, '') AS Responsable
                            FROM dbo.CobranzaGestion g
                            INNER JOIN dbo.CLIENTES cli ON cli.codCliente = g.IdCliente
                            LEFT JOIN dbo.CobranzaDocumento d ON d.IdDocumentoCartera = g.IdDocumentoCartera
                            LEFT JOIN dbo.Usuario u ON u.usu_secuencial = g.UsuarioGestion
                            WHERE (@IdCliente = 0 OR g.IdCliente = @IdCliente)
                              AND (@ResponsableId = 0 OR g.UsuarioGestion = @ResponsableId)
                              AND (@Estado = '' OR g.Resultado = @Estado)
                              AND (@FechaDesde IS NULL OR g.FechaGestion >= @FechaDesde)
                              AND (@FechaHasta IS NULL OR g.FechaGestion < DATEADD(DAY, 1, @FechaHasta))
                            ORDER BY g.FechaGestion DESC";
                    break;
                case "TOP_CLIENTES":
                    sql = @"SELECT TOP 50 Cliente, Identificacion, COUNT(*) AS Documentos, SUM(SaldoPendiente) AS SaldoPendiente,
                                   MAX(DiasMora) AS MaximoDiasMora, MAX(PuntajePrioridad) AS Prioridad
                            FROM dbo.vw_CobranzaCartera
                            WHERE (@IdCliente = 0 OR IdCliente = @IdCliente)
                              AND (@ResponsableId = 0 OR ResponsableCobranzaId = @ResponsableId)
                              AND (@FechaDesde IS NULL OR FechaVencimiento >= @FechaDesde)
                              AND (@FechaHasta IS NULL OR FechaVencimiento < DATEADD(DAY, 1, @FechaHasta))
                            GROUP BY Cliente, Identificacion
                            ORDER BY SaldoPendiente DESC, MaximoDiasMora DESC";
                    break;
                case "ESTADOS_ESPECIALES":
                    sql = @"SELECT Cliente, Identificacion, NumeroDocumento, FechaVencimiento, SaldoPendiente, DiasMora,
                                   EstadoCobranza, ResponsableCobranza, MotivoPrioridad
                            FROM dbo.vw_CobranzaCartera
                            WHERE EstadoCobranza IN ('DISPUTA', 'SUSPENDIDO', 'CANCELADO', 'INCOBRABLE', 'ACUERDO_INCUMPLIDO', 'PROMESA_INCUMPLIDA')
                              AND (@IdCliente = 0 OR IdCliente = @IdCliente)
                              AND (@ResponsableId = 0 OR ResponsableCobranzaId = @ResponsableId)
                              AND (@Estado = '' OR EstadoCobranza = @Estado)
                              AND (@FechaDesde IS NULL OR FechaVencimiento >= @FechaDesde)
                              AND (@FechaHasta IS NULL OR FechaVencimiento < DATEADD(DAY, 1, @FechaHasta))
                            ORDER BY PuntajePrioridad DESC, DiasMora DESC";
                    break;
                default:
                    sql = @"SELECT Cliente, Identificacion, NumeroDocumento, FechaEmision, FechaVencimiento, MontoOriginal,
                                   MontoPagado, SaldoPendiente, EstadoCobranza, DiasMora, RangoAntiguedad,
                                   ResponsableCobranza, NivelPrioridad, MotivoPrioridad
                            FROM dbo.vw_CobranzaCartera
                            WHERE (@IdCliente = 0 OR IdCliente = @IdCliente)
                              AND (@ResponsableId = 0 OR ResponsableCobranzaId = @ResponsableId)
                              AND (@Estado = '' OR EstadoCobranza = @Estado)
                              AND (@FechaDesde IS NULL OR FechaVencimiento >= @FechaDesde)
                              AND (@FechaHasta IS NULL OR FechaVencimiento < DATEADD(DAY, 1, @FechaHasta))
                            ORDER BY PuntajePrioridad DESC, DiasMora DESC";
                    break;
            }

            return EjecutarTabla(sql, CrearParametros(
                new SqlParameter("@IdCliente", filtro.IdCliente),
                new SqlParameter("@ResponsableId", filtro.ResponsableId),
                new SqlParameter("@Estado", (filtro.Estado ?? string.Empty).Trim()),
                new SqlParameter("@FechaDesde", ValorNullable(filtro.FechaDesde)),
                new SqlParameter("@FechaHasta", ValorNullable(filtro.FechaHasta))));
        }

        public void RegistrarExportacionReporte(string tipoReporte, string formato, int usuarioId, int totalRegistros)
        {
            RegistrarBitacora("CobranzaReporte", 0, "EXPORTAR_" + (formato ?? string.Empty).ToUpperInvariant(), null,
                tipoReporte + " | registros=" + totalRegistros, usuarioId, "Exportacion de informacion de cartera.");
        }

        public void AnularPago(int idPago, int usuarioId, string motivo)
        {
            if (!EsquemaPagosCobranzaDisponible())
                throw new InvalidOperationException(ObtenerMensajeEsquemaPagos());
            if (idPago <= 0)
                throw new InvalidOperationException("Seleccione un pago valido.");
            if (string.IsNullOrWhiteSpace(motivo))
                throw new InvalidOperationException("Ingrese el motivo de anulacion.");

            DataTable pago = EjecutarTabla(
                "SELECT IdDocumentoCartera, IdCliente FROM dbo.CobranzaPago WHERE IdPago = @IdPago",
                CrearParametros(new SqlParameter("@IdPago", idPago)));
            if (pago.Rows.Count == 0)
                throw new InvalidOperationException("El pago no existe.");
            int idDocumento = Convert.ToInt32(pago.Rows[0]["IdDocumentoCartera"]);
            int idCliente = Convert.ToInt32(pago.Rows[0]["IdCliente"]);

            int afectados = EjecutarNonQuery(
                @"UPDATE dbo.CobranzaPago
                  SET Estado = 'ANULADO', Observacion = CONCAT(ISNULL(Observacion, ''), ' | ANULADO: ', @Motivo)
                  WHERE IdPago = @IdPago AND Estado <> 'ANULADO'",
                CrearParametros(new SqlParameter("@IdPago", idPago), new SqlParameter("@Motivo", motivo.Trim())));
            if (afectados == 0)
                throw new InvalidOperationException("El pago ya fue anulado o no existe.");

            RegistrarBitacora("CobranzaPago", idPago, "ANULAR", "REGISTRADO", "ANULADO", usuarioId, motivo.Trim());
            RecalcularCuotasDocumento(idDocumento);
            HttpRuntime.Cache.Remove(SyncCacheKey);
            SincronizarDocumentos(true);
        }

        private decimal ObtenerSaldoDisponibleParaRegistro(SqlConnection connection, SqlTransaction transaction,
            int idDocumentoCartera, int idCliente, int idValidacionExcluir, string filtroPlazoComercial = "", bool sinComprobante = false)
        {
            string ventaComercial = string.IsNullOrEmpty(filtroPlazoComercial) ? string.Empty : @"
                INNER JOIN dbo.GTCLIENTESSERVICIOS clienteServicio ON clienteServicio.sec = documento.IdOrigen
                    AND documento.OrigenDocumento = 'GTCLIENTESSERVICIOS'";
            string sql = @"
                IF @SinComprobante = 1 AND OBJECT_ID('dbo.GTCLIENTEGRUPOTERCERAEDAD','U') IS NOT NULL
                BEGIN
                    IF EXISTS(SELECT 1
                        FROM dbo.CobranzaDocumento d
                        JOIN dbo.GTCLIENTESSERVICIOS v ON d.OrigenDocumento='GTCLIENTESSERVICIOS' AND v.sec=d.IdOrigen
                        LEFT JOIN dbo.GTCLIENTEGRUPOTERCERAEDAD g ON g.ClienteId=v.idCliente
                        WHERE d.IdDocumentoCartera=@IdDocumentoCartera AND d.IdCliente=@IdCliente
                            AND v.idServicio=61 AND ISNULL(g.Grupo,2)<>1)
                        THROW 51182, 'Adjunte una imagen del comprobante de pago para Tercera Edad Grupo 2.', 1;
                END;
                SELECT CAST(
                    CASE
                        WHEN documento.SaldoPendiente - ISNULL(reserva.MontoReservado, 0) < 0 THEN 0
                        ELSE documento.SaldoPendiente - ISNULL(reserva.MontoReservado, 0)
                    END AS DECIMAL(18,2)) AS SaldoDisponible
                FROM dbo.CobranzaDocumento documento WITH (UPDLOCK, HOLDLOCK)" + ventaComercial + @"
                OUTER APPLY
                (
                    SELECT SUM(pendiente.MontoPagado) AS MontoReservado
                    FROM
                    (
                        SELECT validacion.MontoPagado
                        FROM dbo.CobranzaPagoValidacion validacion WITH (UPDLOCK, HOLDLOCK)
                        WHERE validacion.Estado = 'STAND_BY'
                          AND ISNULL(validacion.EsGlobal, 0) = 0
                          AND validacion.IdDocumentoCartera = documento.IdDocumentoCartera
                          AND (@IdValidacionExcluir = 0 OR validacion.IdValidacion <> @IdValidacionExcluir)
                        UNION ALL
                        SELECT detalle.MontoPagado
                        FROM dbo.CobranzaPagoValidacionDetalle detalle WITH (UPDLOCK, HOLDLOCK)
                        INNER JOIN dbo.CobranzaPagoValidacion validacion WITH (UPDLOCK, HOLDLOCK)
                                ON validacion.IdValidacion = detalle.IdValidacion
                        WHERE validacion.Estado = 'STAND_BY'
                          AND ISNULL(validacion.EsGlobal, 0) = 1
                          AND detalle.IdDocumentoCartera = documento.IdDocumentoCartera
                          AND (@IdValidacionExcluir = 0 OR validacion.IdValidacion <> @IdValidacionExcluir)
                    ) pendiente
                ) reserva
                WHERE documento.IdDocumentoCartera = @IdDocumentoCartera
                  AND documento.IdCliente = @IdCliente" + filtroPlazoComercial + ";";

            using (SqlCommand command = new SqlCommand(sql, connection, transaction))
            {
                command.Parameters.Add(new SqlParameter("@IdDocumentoCartera", idDocumentoCartera));
                command.Parameters.Add(new SqlParameter("@IdCliente", idCliente));
                command.Parameters.Add(new SqlParameter("@IdValidacionExcluir", idValidacionExcluir));
                command.Parameters.Add(new SqlParameter("@SinComprobante", sinComprobante));
                object resultado = command.ExecuteScalar();
                if (resultado == null || resultado == DBNull.Value)
                    throw new InvalidOperationException(string.IsNullOrEmpty(filtroPlazoComercial)
                        ? "No se encontro el documento seleccionado para registrar el pago."
                        : "El documento ya no está habilitado para cobro desde Comercial. Actualice la bandeja de cobros.");
                return Convert.ToDecimal(resultado);
            }
        }

        private static bool TieneComprobante(CobranzaPagoInput pago)
        {
            return pago.TamanoBytes > 0 && !string.IsNullOrWhiteSpace(pago.RutaArchivo);
        }

        public void RegistrarPagoStandBy(CobranzaPagoInput input)
        {
            RegistrarPagoStandBy(input, false);
        }

        internal void RegistrarPagoStandBy(CobranzaPagoInput input, bool soloPlazoComercial, bool soloVentasRegulares = false)
        {
            ValidarEsquema();
            ValidarPagoStandByInput(input);

            string filtroPlazoComercial = soloPlazoComercial ? FiltroPlazoCobroComercial(true, soloVentasRegulares) : string.Empty;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        RegistrarPagoStandByEnTransaccion(connection, transaction, input, filtroPlazoComercial);
                        transaction.Commit();
                    }
                    catch
                    {
                        try { transaction.Rollback(); } catch { }
                        throw;
                    }
                }
            }
        }

        private static void ValidarPagoStandByInput(CobranzaPagoInput input)
        {
            if (input == null)
                throw new ArgumentNullException("input");
            if (input.IdDocumentoCartera <= 0 || input.IdCliente <= 0)
                throw new InvalidOperationException("Seleccione un cliente y documento validos para registrar el pago.");
            if (input.MontoPagado <= 0)
                throw new InvalidOperationException("El monto del pago debe ser mayor a cero.");
            if (string.IsNullOrWhiteSpace(input.MetodoPago))
                throw new InvalidOperationException("Seleccione un metodo de pago.");
        }

        internal void RegistrarPagoStandByEnTransaccion(SqlConnection connection, SqlTransaction transaction,
            CobranzaPagoInput input, string filtroPlazoComercial = "")
        {
            using (SqlCommand cmdEsquema = new SqlCommand(@"SELECT CASE WHEN OBJECT_ID('dbo.CobranzaDocumento','U') IS NOT NULL
                AND OBJECT_ID('dbo.CobranzaPagoValidacion','U') IS NOT NULL THEN 1 ELSE 0 END;", connection, transaction))
            {
                if (Convert.ToInt32(cmdEsquema.ExecuteScalar()) != 1)
                    throw new InvalidOperationException(ObtenerMensajeEsquema());
            }
            ValidarPagoStandByInput(input);

            decimal saldoDisponible = ObtenerSaldoDisponibleParaRegistro(
                connection, transaction, input.IdDocumentoCartera, input.IdCliente, 0, filtroPlazoComercial, !TieneComprobante(input));
            if (saldoDisponible <= 0)
                throw new InvalidOperationException("El documento seleccionado ya tiene cubierto todo su saldo con pagos registrados o en Stand By.");
            if (input.MontoPagado > saldoDisponible)
                throw new InvalidOperationException("El pago no puede superar el saldo disponible de " + saldoDisponible.ToString("N2") + ".");

            string referenciaNorm = (input.Referencia ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(referenciaNorm))
            {
                using (SqlCommand cmdDup = new SqlCommand(@"
                    SELECT COUNT(1)
                    FROM dbo.CobranzaPagoValidacion WITH (UPDLOCK, HOLDLOCK)
                    WHERE IdDocumentoCartera = @IdDocumentoCartera
                      AND IdCliente = @IdCliente
                      AND Estado IN ('STAND_BY', 'ASIGNADO')
                      AND UPPER(LTRIM(RTRIM(ISNULL(Referencia, '')))) = UPPER(@Referencia)
                      AND MontoPagado = @MontoPagado;", connection, transaction))
                {
                    cmdDup.Parameters.AddWithValue("@IdDocumentoCartera", input.IdDocumentoCartera);
                    cmdDup.Parameters.AddWithValue("@IdCliente", input.IdCliente);
                    cmdDup.Parameters.AddWithValue("@Referencia", referenciaNorm);
                    cmdDup.Parameters.AddWithValue("@MontoPagado", input.MontoPagado);
                    if (Convert.ToInt32(cmdDup.ExecuteScalar()) > 0)
                        throw new InvalidOperationException("Ya existe un pago registrado o pendiente de validación con la misma referencia y monto para este documento.");
                }
            }

            string sql = "INSERT INTO dbo.CobranzaPagoValidacion (EsGlobal, IdCliente, IdDocumentoCartera, FechaPago, MontoPagado, MetodoPago, Referencia, Observacion, NombreArchivo, RutaArchivo, TipoArchivo, TamanoBytes, UsuarioRegistro, Estado) VALUES (0, @IdCliente, @IdDocumentoCartera, @FechaPago, @MontoPagado, @MetodoPago, @Referencia, @Observacion, @NombreArchivo, @RutaArchivo, @TipoArchivo, @TamanoBytes, @UsuarioRegistro, 'STAND_BY')";
            using (SqlCommand cmd = new SqlCommand(sql, connection, transaction))
            {
                cmd.Parameters.AddWithValue("@IdCliente", input.IdCliente);
                cmd.Parameters.AddWithValue("@IdDocumentoCartera", input.IdDocumentoCartera);
                cmd.Parameters.AddWithValue("@FechaPago", input.FechaPago);
                cmd.Parameters.AddWithValue("@MontoPagado", input.MontoPagado);
                cmd.Parameters.AddWithValue("@MetodoPago", input.MetodoPago);
                cmd.Parameters.AddWithValue("@Referencia", ValorNullable(referenciaNorm));
                cmd.Parameters.AddWithValue("@Observacion", ValorNullable(input.Observacion));
                cmd.Parameters.AddWithValue("@NombreArchivo", ValorNullable(input.NombreArchivo));
                cmd.Parameters.AddWithValue("@RutaArchivo", ValorNullable(input.RutaArchivo));
                cmd.Parameters.AddWithValue("@TipoArchivo", ValorNullable(input.TipoArchivo));
                cmd.Parameters.AddWithValue("@TamanoBytes", input.TamanoBytes);
                cmd.Parameters.AddWithValue("@UsuarioRegistro", input.UsuarioRegistro);
                cmd.ExecuteNonQuery();
            }

            global::AspxMvc.Cliente360ActividadService.Registrar(connection, transaction, input.IdCliente, input.UsuarioRegistro, "Pago en espera de validación registrado", "Pago pendiente de aprobación.");
        }

        internal static readonly string[] ExtensionesComprobantePermitidas = { ".jpg", ".jpeg", ".jpe", ".png", ".gif", ".bmp", ".webp", ".tif", ".tiff" };
        internal const int TamanoMaximoComprobanteBytes = 8 * 1024 * 1024;

        internal static void PrepararComprobanteImagen(HttpPostedFile archivo, HttpServerUtility server, string prefijo,
            CobranzaPagoInput input, out string rutaFisica)
        {
            rutaFisica = string.Empty;
            if (archivo == null || archivo.ContentLength <= 0)
                throw new InvalidOperationException("El archivo del comprobante no contiene datos.");

            string extension = System.IO.Path.GetExtension(archivo.FileName);
            if (string.IsNullOrWhiteSpace(extension))
                throw new InvalidOperationException("El comprobante debe tener una extension valida.");

            extension = extension.ToLowerInvariant();
            bool permitido = ExtensionesComprobantePermitidas.Any(item => item == extension);
            if (!permitido)
                throw new InvalidOperationException("Solo se permiten comprobantes en formato de imagen (JPG, JPEG, JPE, PNG, GIF, BMP, WEBP, TIF o TIFF).");

            if (archivo.ContentLength > TamanoMaximoComprobanteBytes)
                throw new InvalidOperationException("El comprobante supera el tamano maximo permitido de 8 MB.");

            ValidarContenidoImagen(archivo, extension);

            string carpetaRelativa = "~/archivosCobranza/comprobantes/" + DateTime.Today.ToString("yyyyMM") + "/";
            string carpetaFisica = server.MapPath(carpetaRelativa);
            if (!System.IO.Directory.Exists(carpetaFisica))
                System.IO.Directory.CreateDirectory(carpetaFisica);

            string nombreBase = (string.IsNullOrWhiteSpace(prefijo) ? "cob_" : prefijo)
                + DateTime.Now.ToString("yyyyMMddHHmmssfff") + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
            string nombreArchivo = nombreBase + extension;

            rutaFisica = System.IO.Path.Combine(carpetaFisica, nombreArchivo);
            input.NombreArchivo = nombreArchivo;
            input.RutaArchivo = carpetaRelativa + nombreArchivo;
            input.TipoArchivo = archivo.ContentType;
            input.TamanoBytes = archivo.ContentLength;
        }

        internal static void ValidarContenidoImagen(HttpPostedFile archivo, string extension)
        {
            byte[] cabecera = new byte[12];
            System.IO.Stream flujo = archivo.InputStream;
            if (flujo.CanSeek)
                flujo.Position = 0;

            int leidos = flujo.Read(cabecera, 0, cabecera.Length);
            if (flujo.CanSeek)
                flujo.Position = 0;

            bool esImagen = (extension == ".jpg" || extension == ".jpeg" || extension == ".jpe")
                ? leidos >= 3 && cabecera[0] == 0xFF && cabecera[1] == 0xD8 && cabecera[2] == 0xFF
                : extension == ".png"
                    ? leidos >= 8 && cabecera[0] == 0x89 && cabecera[1] == 0x50 && cabecera[2] == 0x4E && cabecera[3] == 0x47 && cabecera[4] == 0x0D && cabecera[5] == 0x0A && cabecera[6] == 0x1A && cabecera[7] == 0x0A
                    : extension == ".gif"
                        ? leidos >= 6 && cabecera[0] == 0x47 && cabecera[1] == 0x49 && cabecera[2] == 0x46 && cabecera[3] == 0x38 && (cabecera[4] == 0x37 || cabecera[4] == 0x39) && cabecera[5] == 0x61
                        : extension == ".bmp"
                            ? leidos >= 2 && cabecera[0] == 0x42 && cabecera[1] == 0x4D
                            : extension == ".webp"
                                ? leidos >= 12 && cabecera[0] == 0x52 && cabecera[1] == 0x49 && cabecera[2] == 0x46 && cabecera[3] == 0x46 && cabecera[8] == 0x57 && cabecera[9] == 0x45 && cabecera[10] == 0x42 && cabecera[11] == 0x50
                                : (extension == ".tif" || extension == ".tiff")
                                    && leidos >= 4
                                    && ((cabecera[0] == 0x49 && cabecera[1] == 0x49 && cabecera[2] == 0x2A && cabecera[3] == 0x00)
                                        || (cabecera[0] == 0x4D && cabecera[1] == 0x4D && cabecera[2] == 0x00 && cabecera[3] == 0x2A));

            if (!esImagen)
                throw new InvalidOperationException("El archivo no corresponde a una imagen valida.");
        }

        public void RegistrarPagoGlobalStandBy(CobranzaPagoInput pagoGlobalBase, List<CobranzaPagoInput> distribuciones)
        {
            RegistrarPagoGlobalStandBy(pagoGlobalBase, distribuciones, false);
        }

        internal void RegistrarPagoGlobalStandBy(CobranzaPagoInput pagoGlobalBase, List<CobranzaPagoInput> distribuciones,
            bool soloPlazoComercial, bool soloVentasRegulares = false)
        {
            ValidarEsquema();
            if (pagoGlobalBase == null)
                throw new ArgumentNullException("pagoGlobalBase");
            if (pagoGlobalBase.IdCliente <= 0 || pagoGlobalBase.MontoPagado <= 0)
                throw new InvalidOperationException("Seleccione un cliente e ingrese un monto global valido.");
            if (string.IsNullOrWhiteSpace(pagoGlobalBase.MetodoPago))
                throw new InvalidOperationException("Seleccione un metodo de pago.");

            decimal totalDistribuido = distribuciones == null
                ? 0m
                : distribuciones.Where(item => item != null && item.MontoPagado > 0).Sum(item => item.MontoPagado);
            if (totalDistribuido > pagoGlobalBase.MontoPagado)
                throw new InvalidOperationException("El total distribuido no puede superar el monto del pago global.");

            string filtroPlazoComercial = soloPlazoComercial ? FiltroPlazoCobroComercial(true, soloVentasRegulares) : string.Empty;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string sqlVal = "INSERT INTO dbo.CobranzaPagoValidacion (EsGlobal, IdCliente, IdDocumentoCartera, FechaPago, MontoPagado, MetodoPago, Referencia, Observacion, NombreArchivo, RutaArchivo, TipoArchivo, TamanoBytes, UsuarioRegistro, Estado) VALUES (1, @IdCliente, NULL, @FechaPago, @MontoPagado, @MetodoPago, @Referencia, @Observacion, @NombreArchivo, @RutaArchivo, @TipoArchivo, @TamanoBytes, @UsuarioRegistro, 'STAND_BY'); SELECT CAST(SCOPE_IDENTITY() AS INT);";
                        
                        int idValidacion = 0;
                        using (SqlCommand cmd = new SqlCommand(sqlVal, connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@IdCliente", pagoGlobalBase.IdCliente);
                            cmd.Parameters.AddWithValue("@FechaPago", pagoGlobalBase.FechaPago);
                            cmd.Parameters.AddWithValue("@MontoPagado", pagoGlobalBase.MontoPagado);
                            cmd.Parameters.AddWithValue("@MetodoPago", pagoGlobalBase.MetodoPago);
                            cmd.Parameters.AddWithValue("@Referencia", ValorNullable(pagoGlobalBase.Referencia));
                            cmd.Parameters.AddWithValue("@Observacion", ValorNullable(pagoGlobalBase.Observacion));
                            cmd.Parameters.AddWithValue("@NombreArchivo", ValorNullable(pagoGlobalBase.NombreArchivo));
                            cmd.Parameters.AddWithValue("@RutaArchivo", ValorNullable(pagoGlobalBase.RutaArchivo));
                            cmd.Parameters.AddWithValue("@TipoArchivo", ValorNullable(pagoGlobalBase.TipoArchivo));
                            cmd.Parameters.AddWithValue("@TamanoBytes", pagoGlobalBase.TamanoBytes);
                            cmd.Parameters.AddWithValue("@UsuarioRegistro", pagoGlobalBase.UsuarioRegistro);
                            idValidacion = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        if (distribuciones != null && distribuciones.Count > 0)
                        {
                            foreach (var dist in distribuciones)
                            {
                                if (dist == null || dist.MontoPagado <= 0)
                                    continue;
                                if (dist.IdCliente <= 0 || dist.IdDocumentoCartera <= 0)
                                    throw new InvalidOperationException("Todas las distribuciones deben tener un cliente y documento validos.");

                                decimal saldoDisponible = ObtenerSaldoDisponibleParaRegistro(
                                    connection, transaction, dist.IdDocumentoCartera, dist.IdCliente, 0, filtroPlazoComercial, !TieneComprobante(pagoGlobalBase));
                                if (dist.MontoPagado > saldoDisponible)
                                    throw new InvalidOperationException("La distribucion no puede superar el saldo disponible de " + saldoDisponible.ToString("N2") + ".");

                                string sqlDet = "INSERT INTO dbo.CobranzaPagoValidacionDetalle (IdValidacion, IdClienteDestino, IdDocumentoCartera, MontoPagado) VALUES (@IdValidacion, @IdClienteDestino, @IdDocumentoCartera, @MontoPagado)";
                                using (SqlCommand cmdDet = new SqlCommand(sqlDet, connection, transaction))
                                {
                                    cmdDet.Parameters.AddWithValue("@IdValidacion", idValidacion);
                                    cmdDet.Parameters.AddWithValue("@IdClienteDestino", dist.IdCliente);
                                    cmdDet.Parameters.AddWithValue("@IdDocumentoCartera", dist.IdDocumentoCartera);
                                    cmdDet.Parameters.AddWithValue("@MontoPagado", dist.MontoPagado);
                                    cmdDet.ExecuteNonQuery();
                                }
                            }
                        }

                        global::AspxMvc.Cliente360ActividadService.Registrar(connection, transaction, pagoGlobalBase.IdCliente, pagoGlobalBase.UsuarioRegistro, "Pago en espera de validación registrado", "Pago pendiente de aprobación."); transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public DataTable ObtenerPagosStandBy(string estado)
        {
            return ObtenerPagosStandBy(estado, 0);
        }

        private const string DatosVentaPagoSql = @"NULLIF(LTRIM(RTRIM(venta.proceso)), '') AS NumeroProceso,
                    NULLIF(LTRIM(RTRIM(servicio.descripcion)), '') AS Servicio,
                    CASE WHEN doc.OrigenDocumento <> 'GTCLIENTESSERVICIOS'
                         THEN NULLIF(LTRIM(RTRIM(doc.NumeroDocumento)), '') END AS DocumentoExterno";

        private const string VinculoVentaPagoSql = @"
                LEFT JOIN dbo.GTCLIENTESSERVICIOS venta ON doc.OrigenDocumento = 'GTCLIENTESSERVICIOS' AND venta.sec = doc.IdOrigen
                LEFT JOIN dbo.GTSERVICIOS servicio ON servicio.idServicio = venta.idServicio";

        internal DataTable ObtenerPagosStandBy(string estado, int idValidacion)
        {
            string filtroPago = idValidacion > 0 ? " AND v.IdValidacion = @IdValidacion" : string.Empty;
            return EjecutarTabla(
                @"SELECT v.IdValidacion, v.EsGlobal, v.IdCliente, v.IdDocumentoCartera, v.FechaPago, v.MontoPagado,
                    v.MetodoPago, v.Referencia, v.Observacion, v.NombreArchivo, v.RutaArchivo, v.FechaRegistro, v.FechaValidacion, v.Estado,
                    ISNULL(NULLIF(LTRIM(RTRIM(c.nombreRazonSocial)), ''), 'DESCONOCIDO') AS Cliente,
                    ISNULL(NULLIF(LTRIM(RTRIM(u.usu_nombre)), ''), 'DESCONOCIDO') AS UsuarioRegistroNombre, " + DatosVentaPagoSql + @"
                FROM dbo.CobranzaPagoValidacion v
                LEFT JOIN dbo.CLIENTES c ON c.codCliente = v.IdCliente
                LEFT JOIN dbo.Usuario u ON u.usu_secuencial = v.UsuarioRegistro
                LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = v.IdDocumentoCartera"
                + VinculoVentaPagoSql + " WHERE v.Estado = @Estado" + filtroPago + " ORDER BY v.FechaRegistro DESC",
                CrearParametros(new SqlParameter("@Estado", estado), new SqlParameter("@IdValidacion", idValidacion)));
        }

        public DataTable ObtenerPagosStandByPorUsuario(string estado, int usuarioId)
        {
            return EjecutarTabla(
                "SELECT v.IdValidacion, v.EsGlobal, v.IdCliente, v.IdDocumentoCartera, v.FechaPago, v.MontoPagado, v.MetodoPago, v.Referencia, v.Observacion, v.NombreArchivo, v.RutaArchivo, v.FechaRegistro, v.FechaValidacion, v.Estado, ISNULL(NULLIF(LTRIM(RTRIM(c.nombreRazonSocial)), ''), 'DESCONOCIDO') AS Cliente, ISNULL(NULLIF(LTRIM(RTRIM(u.usu_nombre)), ''), 'DESCONOCIDO') AS UsuarioRegistroNombre FROM dbo.CobranzaPagoValidacion v LEFT JOIN dbo.CLIENTES c ON c.codCliente = v.IdCliente LEFT JOIN dbo.Usuario u ON u.usu_secuencial = v.UsuarioRegistro WHERE v.Estado = @Estado AND v.UsuarioRegistro = @UsuarioId ORDER BY v.FechaRegistro DESC",
                CrearParametros(new SqlParameter("@Estado", estado), new SqlParameter("@UsuarioId", usuarioId)));
        }

        public void ActualizarPagoStandBy(int idValidacion, DateTime fechaPago, decimal montoPagado,
            string metodoPago, string referencia, string observacion, int usuarioId, bool soloRegistrosPropios)
        {
            ValidarEsquema();
            if (idValidacion <= 0)
                throw new InvalidOperationException("Seleccione un pago valido.");
            if (montoPagado <= 0)
                throw new InvalidOperationException("El monto debe ser mayor a cero.");
            if (string.IsNullOrWhiteSpace(metodoPago))
                throw new InvalidOperationException("Ingrese el metodo de pago.");

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        bool esGlobal;
                        int idDocumento;
                        int idCliente;
                        decimal distribuido;
                        using (SqlCommand command = new SqlCommand(
                            @"SELECT v.EsGlobal, v.IdDocumentoCartera, v.IdCliente,
                                     ISNULL((SELECT SUM(d.MontoPagado)
                                             FROM dbo.CobranzaPagoValidacionDetalle d
                                             WHERE d.IdValidacion = v.IdValidacion), 0) AS TotalDistribuido
                              FROM dbo.CobranzaPagoValidacion v WITH (UPDLOCK, HOLDLOCK)
                              WHERE v.IdValidacion = @IdValidacion AND v.Estado = 'STAND_BY'
                                AND (@SoloPropios = 0 OR v.UsuarioRegistro = @UsuarioId)", connection, transaction))
                        {
                            command.Parameters.Add(new SqlParameter("@IdValidacion", idValidacion));
                            command.Parameters.Add(new SqlParameter("@SoloPropios", soloRegistrosPropios));
                            command.Parameters.Add(new SqlParameter("@UsuarioId", usuarioId));
                            using (SqlDataReader reader = command.ExecuteReader())
                            {
                                if (!reader.Read())
                                    throw new InvalidOperationException("El pago ya no esta disponible para editar.");
                                esGlobal = Convert.ToBoolean(reader["EsGlobal"]);
                                idDocumento = reader["IdDocumentoCartera"] == DBNull.Value ? 0 : Convert.ToInt32(reader["IdDocumentoCartera"]);
                                idCliente = Convert.ToInt32(reader["IdCliente"]);
                                distribuido = Convert.ToDecimal(reader["TotalDistribuido"]);
                            }
                        }

                        if (esGlobal && montoPagado < distribuido)
                            throw new InvalidOperationException("El monto global no puede ser menor al total distribuido.");
                        if (!esGlobal)
                        {
                            decimal saldoDisponible = ObtenerSaldoDisponibleParaRegistro(
                                connection, transaction, idDocumento, idCliente, idValidacion);
                            if (montoPagado > saldoDisponible)
                                throw new InvalidOperationException("El pago no puede superar el saldo disponible de " + saldoDisponible.ToString("N2") + ".");
                        }

                        int afectados;
                        using (SqlCommand command = new SqlCommand(
                            @"UPDATE dbo.CobranzaPagoValidacion
                              SET FechaPago = @FechaPago, MontoPagado = @MontoPagado, MetodoPago = @MetodoPago,
                                  Referencia = @Referencia, Observacion = @Observacion
                              WHERE IdValidacion = @IdValidacion AND Estado = 'STAND_BY'
                                AND (@SoloPropios = 0 OR UsuarioRegistro = @UsuarioId)", connection, transaction))
                        {
                            command.Parameters.Add(new SqlParameter("@FechaPago", fechaPago.Date));
                            command.Parameters.Add(new SqlParameter("@MontoPagado", montoPagado));
                            command.Parameters.Add(new SqlParameter("@MetodoPago", metodoPago.Trim()));
                            command.Parameters.Add(new SqlParameter("@Referencia", ValorNullable(referencia)));
                            command.Parameters.Add(new SqlParameter("@Observacion", ValorNullable(observacion)));
                            command.Parameters.Add(new SqlParameter("@IdValidacion", idValidacion));
                            command.Parameters.Add(new SqlParameter("@SoloPropios", soloRegistrosPropios));
                            command.Parameters.Add(new SqlParameter("@UsuarioId", usuarioId));
                            afectados = command.ExecuteNonQuery();
                        }

                        if (afectados == 0)
                            throw new InvalidOperationException("El pago ya no esta disponible para editar.");
                        transaction.Commit();
                    }
                    catch
                    {
                        try { transaction.Rollback(); } catch { }
                        throw;
                    }
                }
            }

            RegistrarBitacora("CobranzaPagoValidacion", idValidacion, "EDITAR_STAND_BY", "STAND_BY", "STAND_BY", usuarioId,
                "Se actualizaron los datos del pago pendiente de asignacion.");
        }

        public void EliminarPagoStandBy(int idValidacion, int usuarioId, bool soloRegistrosPropios)
        {
            ValidarEsquema();
            int afectados = EjecutarNonQuery(
                @"UPDATE dbo.CobranzaPagoValidacion
                  SET Estado = 'ELIMINADO', UsuarioValidador = @Usuario, FechaValidacion = GETDATE()
                  WHERE IdValidacion = @IdValidacion AND Estado = 'STAND_BY'
                    AND (@SoloPropios = 0 OR UsuarioRegistro = @Usuario)",
                CrearParametros(new SqlParameter("@Usuario", usuarioId), new SqlParameter("@IdValidacion", idValidacion),
                    new SqlParameter("@SoloPropios", soloRegistrosPropios)));
            if (afectados == 0)
                throw new InvalidOperationException("El pago ya fue procesado o eliminado.");

            RegistrarBitacora("CobranzaPagoValidacion", idValidacion, "ELIMINAR_STAND_BY", "STAND_BY", "ELIMINADO", usuarioId,
                "Registro eliminado antes de su asignacion.");
        }

        public DataTable ObtenerResumenPagosAprobados()
        {
            ValidarEsquema();
            return EjecutarTabla(
                @"SELECT v.IdValidacion, v.FechaValidacion, v.FechaPago, v.EsGlobal,
                         ISNULL(NULLIF(LTRIM(RTRIM(c.nombreRazonSocial)), ''), 'DESCONOCIDO') AS Cliente,
                         v.MontoPagado, v.MetodoPago, v.Referencia,
                         ISNULL(NULLIF(LTRIM(RTRIM(ur.usu_nombre)), ''), 'DESCONOCIDO') AS RegistradoPor,
                         ISNULL(NULLIF(LTRIM(RTRIM(uv.usu_nombre)), ''), 'DESCONOCIDO') AS AprobadoPor,
                         COUNT(p.IdPago) AS PagosAplicados,
                         ISNULL(SUM(p.MontoPagado), 0) AS TotalAplicado,
                         ISNULL((SELECT SUM(g.valor) FROM dbo.GTPAGOS g
                                 WHERE g.IdValidacionOrigen = v.IdValidacion AND ISNULL(g.estado, '') <> 'ANULADO'), 0) AS CreditoNoDistribuido
                  FROM dbo.CobranzaPagoValidacion v
                  LEFT JOIN dbo.CLIENTES c ON c.codCliente = v.IdCliente
                  LEFT JOIN dbo.Usuario ur ON ur.usu_secuencial = v.UsuarioRegistro
                  LEFT JOIN dbo.Usuario uv ON uv.usu_secuencial = v.UsuarioValidador
                  LEFT JOIN dbo.CobranzaPago p ON p.IdValidacionOrigen = v.IdValidacion
                      AND ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                  WHERE v.Estado = 'ASIGNADO'
                  GROUP BY v.IdValidacion, v.FechaValidacion, v.FechaPago, v.EsGlobal,
                           c.nombreRazonSocial, v.MontoPagado, v.MetodoPago, v.Referencia,
                           ur.usu_nombre, uv.usu_nombre
                  ORDER BY v.FechaValidacion DESC, v.IdValidacion DESC", null);
        }

        public void AnularPagoAprobadoYReabrir(int idValidacion, int usuarioId, string motivo)
        {
            ValidarEsquema();
            if (idValidacion <= 0)
                throw new InvalidOperationException("Seleccione un pago aprobado valido.");
            if (string.IsNullOrWhiteSpace(motivo))
                throw new InvalidOperationException("Ingrese el motivo de anulacion.");

            List<int> documentos = new List<int>();
            bool tieneCreditoGlobal = false;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        string estado = Convert.ToString(EjecutarEscalar(connection, transaction,
                            "SELECT Estado FROM dbo.CobranzaPagoValidacion WITH (UPDLOCK) WHERE IdValidacion = @IdValidacion",
                            CrearParametros(new SqlParameter("@IdValidacion", idValidacion))));
                        if (estado != "ASIGNADO")
                            throw new InvalidOperationException("La aprobacion ya no esta disponible para anular.");

                        using (SqlCommand cmdDocs = new SqlCommand(
                            @"SELECT DISTINCT IdDocumentoCartera FROM dbo.CobranzaPago
                              WHERE IdValidacionOrigen = @IdValidacion
                                AND ISNULL(Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')", connection, transaction))
                        {
                            cmdDocs.Parameters.AddWithValue("@IdValidacion", idValidacion);
                            using (SqlDataReader reader = cmdDocs.ExecuteReader())
                                while (reader.Read()) documentos.Add(Convert.ToInt32(reader[0]));
                        }

                        using (SqlCommand cmdCredito = new SqlCommand(
                            @"SELECT COUNT(1) FROM dbo.GTPAGOS
                              WHERE IdValidacionOrigen = @IdValidacion AND ISNULL(estado, '') <> 'ANULADO'", connection, transaction))
                        {
                            cmdCredito.Parameters.AddWithValue("@IdValidacion", idValidacion);
                            tieneCreditoGlobal = Convert.ToInt32(cmdCredito.ExecuteScalar()) > 0;
                        }

                        if (documentos.Count == 0 && !tieneCreditoGlobal)
                            throw new InvalidOperationException("No se encontraron pagos activos vinculados a esta aprobacion.");

                        using (SqlCommand cmdPagos = new SqlCommand(
                            @"UPDATE dbo.CobranzaPago SET Estado = 'ANULADO',
                                  Observacion = CONCAT(ISNULL(Observacion, ''), ' | ANULADO DESDE RESUMEN: ', @Motivo)
                              WHERE IdValidacionOrigen = @IdValidacion
                                AND ISNULL(Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')", connection, transaction))
                        {
                            cmdPagos.Parameters.AddWithValue("@IdValidacion", idValidacion);
                            cmdPagos.Parameters.AddWithValue("@Motivo", motivo.Trim());
                            cmdPagos.ExecuteNonQuery();
                        }

                        using (SqlCommand cmdCredito = new SqlCommand(
                            @"UPDATE dbo.GTPAGOS SET estado = 'ANULADO'
                              WHERE IdValidacionOrigen = @IdValidacion AND ISNULL(estado, '') <> 'ANULADO'", connection, transaction))
                        {
                            cmdCredito.Parameters.AddWithValue("@IdValidacion", idValidacion);
                            cmdCredito.ExecuteNonQuery();
                        }

                        using (SqlCommand cmdValidacion = new SqlCommand(
                            @"UPDATE dbo.CobranzaPagoValidacion
                              SET Estado = 'STAND_BY', UsuarioValidador = NULL, FechaValidacion = NULL,
                                  ObservacionValidador = @Motivo
                              WHERE IdValidacion = @IdValidacion AND Estado = 'ASIGNADO'", connection, transaction))
                        {
                            cmdValidacion.Parameters.AddWithValue("@IdValidacion", idValidacion);
                            cmdValidacion.Parameters.AddWithValue("@Motivo", motivo.Trim());
                            if (cmdValidacion.ExecuteNonQuery() == 0)
                                throw new InvalidOperationException("La aprobacion ya no esta disponible para anular.");
                        }

                        RegistrarBitacora(connection, transaction, "CobranzaPagoValidacion", idValidacion,
                            "ANULAR_Y_REABRIR", "ASIGNADO", "STAND_BY", usuarioId, motivo.Trim());
                        transaction.Commit();
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }

            foreach (int idDocumento in documentos.Distinct())
                RecalcularCuotasDocumento(idDocumento);
            HttpRuntime.Cache.Remove(SyncCacheKey);
            SincronizarDocumentos(true);
        }
        
        public DataTable ObtenerDetallesValidacion(int idValidacion)
        {
            return EjecutarTabla(
                @"SELECT d.IdDetalle, d.IdClienteDestino, d.IdDocumentoCartera, d.MontoPagado,
                    ISNULL(NULLIF(LTRIM(RTRIM(c.nombreRazonSocial)), ''), 'DESCONOCIDO') AS ClienteDestino,
                    ISNULL(doc.NumeroDocumento, 'N/A') AS NumeroDocumento, " + DatosVentaPagoSql + @"
                FROM dbo.CobranzaPagoValidacionDetalle d
                LEFT JOIN dbo.CLIENTES c ON c.codCliente = d.IdClienteDestino
                LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = d.IdDocumentoCartera"
                + VinculoVentaPagoSql + " WHERE d.IdValidacion = @IdValidacion",
                CrearParametros(new SqlParameter("@IdValidacion", idValidacion)));
        }

        public void AprobarPagoStandBy(int idValidacion, int idUsuarioValidador)
        {
            ValidarEsquema();
            if (!EsquemaPagosCobranzaDisponible())
                throw new InvalidOperationException(ObtenerMensajeEsquemaPagos());

            SincronizarDocumentos(true);

            var ventasAfectadas = new HashSet<int>();
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    bool esGlobal;
                    var pago = LeerPagoStandBy(connection, transaction, idValidacion, out esGlobal);
                    if (esGlobal)
                    {
                        var distribuciones = LeerDistribucionesStandBy(connection, transaction, idValidacion);
                        RegistrarPagoGlobal(connection, transaction, pago, distribuciones, ventasAfectadas);
                    }
                    else if (!PagoIndividualYaAplicado(connection, transaction, pago))
                    {
                        int ventaOrigen;
                        RegistrarPago(connection, transaction, pago, out ventaOrigen);
                        if (ventaOrigen > 0)
                            ventasAfectadas.Add(ventaOrigen);
                    }

                    EjecutarNonQuery(connection, transaction,
                        "UPDATE dbo.CobranzaPagoValidacion SET Estado = 'ASIGNADO', UsuarioValidador = @User, FechaValidacion = GETDATE() WHERE IdValidacion = @IdValidacion",
                        CrearParametros(new SqlParameter("@User", idUsuarioValidador), new SqlParameter("@IdValidacion", idValidacion)));
                    global::AspxMvc.Cliente360ActividadService.RegistrarCobranza(connection, transaction,
                        "CobranzaPagoValidacion", idValidacion, idUsuarioValidador, "APROBAR");
                    GestionTributaria.DevolucionLiquidacionService.ConfirmarOperacionFinanciera(transaction);
                }
            }

            ActualizarVentasDePagos(ventasAfectadas, idUsuarioValidador);
        }

        private static CobranzaPagoInput LeerPagoStandBy(SqlConnection connection, SqlTransaction transaction, int idValidacion, out bool esGlobal)
        {
            using (var cmd = new SqlCommand(@"
SELECT Estado, EsGlobal, IdCliente, IdDocumentoCartera, FechaPago, MontoPagado, MetodoPago, Referencia,
       Observacion, UsuarioRegistro, NombreArchivo, RutaArchivo, TipoArchivo, TamanoBytes
FROM dbo.CobranzaPagoValidacion WITH (UPDLOCK) WHERE IdValidacion = @IdValidacion;", connection, transaction))
            {
                cmd.Parameters.AddWithValue("@IdValidacion", idValidacion);
                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        throw new InvalidOperationException("No se encontró el registro de validación.");
                    if (Convert.ToString(reader["Estado"]) != "STAND_BY")
                        throw new InvalidOperationException("El pago ya no está en Stand By.");

                    esGlobal = Convert.ToBoolean(reader["EsGlobal"]);
                    return new CobranzaPagoInput
                    {
                        IdValidacionOrigen = idValidacion,
                        IdCliente = Convert.ToInt32(reader["IdCliente"]),
                        IdDocumentoCartera = reader["IdDocumentoCartera"] != DBNull.Value ? Convert.ToInt32(reader["IdDocumentoCartera"]) : 0,
                        FechaPago = Convert.ToDateTime(reader["FechaPago"]),
                        MontoPagado = Convert.ToDecimal(reader["MontoPagado"]),
                        MetodoPago = Convert.ToString(reader["MetodoPago"]),
                        Referencia = Convert.ToString(reader["Referencia"]),
                        Observacion = Convert.ToString(reader["Observacion"]),
                        UsuarioRegistro = Convert.ToInt32(reader["UsuarioRegistro"]),
                        NombreArchivo = Convert.ToString(reader["NombreArchivo"]),
                        RutaArchivo = Convert.ToString(reader["RutaArchivo"]),
                        TipoArchivo = Convert.ToString(reader["TipoArchivo"]),
                        TamanoBytes = Convert.ToInt64(reader["TamanoBytes"])
                    };
                }
            }
        }

        private static List<CobranzaPagoInput> LeerDistribucionesStandBy(SqlConnection connection, SqlTransaction transaction, int idValidacion)
        {
            if (EjecutarEscalarEntero(connection, transaction, @"
SELECT CASE WHEN EXISTS (
    SELECT 1 FROM dbo.CobranzaPago
    WHERE IdValidacionOrigen = @Id AND ISNULL(Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
) OR EXISTS (
    SELECT 1 FROM dbo.GTPAGOS WHERE IdValidacionOrigen = @Id AND ISNULL(estado, '') <> 'ANULADO'
) THEN 1 ELSE 0 END;", CrearParametros(new SqlParameter("@Id", idValidacion))) != 0)
                throw new InvalidOperationException("El pago global ya tiene movimientos vinculados. Concilie esta aprobación antes de volver a aplicarla.");

            var distribuciones = new List<CobranzaPagoInput>();
            using (var cmd = new SqlCommand(@"
SELECT IdClienteDestino, IdDocumentoCartera, MontoPagado
FROM dbo.CobranzaPagoValidacionDetalle WHERE IdValidacion = @IdValidacion
ORDER BY IdDocumentoCartera, IdDetalle;", connection, transaction))
            {
                cmd.Parameters.AddWithValue("@IdValidacion", idValidacion);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        distribuciones.Add(new CobranzaPagoInput
                        {
                            IdCliente = Convert.ToInt32(reader[0]),
                            IdDocumentoCartera = Convert.ToInt32(reader[1]),
                            MontoPagado = Convert.ToDecimal(reader[2])
                        });
                    }
                }
            }
            return distribuciones;
        }

        private static bool PagoIndividualYaAplicado(SqlConnection connection, SqlTransaction transaction, CobranzaPagoInput pago)
        {
            using (var cmd = new SqlCommand(@"
SELECT IdDocumentoCartera, IdCliente, MontoPagado, FechaPago
FROM dbo.CobranzaPago WHERE IdValidacionOrigen = @IdValidacion
AND ISNULL(Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO');", connection, transaction))
            {
                cmd.Parameters.AddWithValue("@IdValidacion", pago.IdValidacionOrigen);
                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                        return false;

                    bool coincide = Convert.ToInt32(reader[0]) == pago.IdDocumentoCartera
                        && Convert.ToInt32(reader[1]) == pago.IdCliente && Convert.ToDecimal(reader[2]) == pago.MontoPagado
                        && Convert.ToDateTime(reader[3]).Date == pago.FechaPago.Date;
                    if (!coincide || reader.Read())
                        throw new InvalidOperationException("Los movimientos vinculados no coinciden con esta aprobación. Revise el pago en cartera antes de continuar.");

                    return true;
                }
            }
        }

        public void RegistrarPagoGlobal(CobranzaPagoInput pagoGlobalBase, List<CobranzaPagoInput> distribuciones)
        {
            ValidarEsquema();
            if (!EsquemaPagosCobranzaDisponible())
                throw new InvalidOperationException(ObtenerMensajeEsquemaPagos());

            if (pagoGlobalBase == null)
                throw new ArgumentNullException("pagoGlobalBase");

            if (distribuciones != null && distribuciones.Any(item => item.MontoPagado > 0))
                SincronizarDocumentos(true);

            var ventasAfectadas = new HashSet<int>();
            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    RegistrarPagoGlobal(connection, transaction, pagoGlobalBase, distribuciones, ventasAfectadas);
                    GestionTributaria.DevolucionLiquidacionService.ConfirmarOperacionFinanciera(transaction);
                }
            }

            ActualizarVentasDePagos(ventasAfectadas, pagoGlobalBase == null ? 0 : pagoGlobalBase.UsuarioRegistro);
        }

        private void RegistrarPagoGlobal(SqlConnection connection, SqlTransaction transaction, CobranzaPagoInput pagoGlobalBase,
            List<CobranzaPagoInput> distribuciones, HashSet<int> ventasAfectadas)
        {
            decimal totalDistribuido = distribuciones == null ? 0m : distribuciones.Where(item => item.MontoPagado > 0).Sum(item => item.MontoPagado);
            if (totalDistribuido > pagoGlobalBase.MontoPagado)
                throw new InvalidOperationException("El total distribuido no puede superar el monto del pago global.");

            if (distribuciones != null)
            {
                foreach (var dist in distribuciones)
                {
                    if (dist.MontoPagado <= 0)
                        continue;

                    dist.FechaPago = pagoGlobalBase.FechaPago;
                    dist.MetodoPago = pagoGlobalBase.MetodoPago;
                    dist.Referencia = pagoGlobalBase.Referencia;
                    dist.Observacion = pagoGlobalBase.Observacion;
                    dist.UsuarioRegistro = pagoGlobalBase.UsuarioRegistro;
                    dist.NombreArchivo = pagoGlobalBase.NombreArchivo;
                    dist.RutaArchivo = pagoGlobalBase.RutaArchivo;
                    dist.TipoArchivo = pagoGlobalBase.TipoArchivo;
                    dist.TamanoBytes = pagoGlobalBase.TamanoBytes;
                    dist.IdValidacionOrigen = pagoGlobalBase.IdValidacionOrigen;

                    int ventaOrigen;
                    RegistrarPago(connection, transaction, dist, out ventaOrigen);
                    if (ventaOrigen > 0)
                        ventasAfectadas.Add(ventaOrigen);
                }
            }

            decimal saldoSobrante = pagoGlobalBase.MontoPagado - totalDistribuido;
            if (saldoSobrante > 0)
            {
                string nombreCliente = Convert.ToString(EjecutarEscalar(connection, transaction, ConsultaNombreClienteCobranza,
                    CrearParametros(new SqlParameter("@IdCliente", pagoGlobalBase.IdCliente))));
                EjecutarNonQuery(connection, transaction, @"
INSERT INTO dbo.GTPAGOS (fecha, idCliente, nombre, origen, numComprobante, idUser, estado, tipo, valor, IdValidacionOrigen)
VALUES (@fecha, @idCliente, @nombre, 'COBRANZA_GLOBAL', @numComprobante, @idUser, 'CREADO', @tipo, @valor, @IdValidacionOrigen);",
                    CrearParametros(
                        new SqlParameter("@fecha", pagoGlobalBase.FechaPago),
                        new SqlParameter("@idCliente", pagoGlobalBase.IdCliente),
                        new SqlParameter("@nombre", string.IsNullOrWhiteSpace(nombreCliente) ? "DESCONOCIDO" : nombreCliente),
                        new SqlParameter("@numComprobante", string.IsNullOrWhiteSpace(pagoGlobalBase.Referencia) ? (object)DBNull.Value : pagoGlobalBase.Referencia),
                        new SqlParameter("@idUser", pagoGlobalBase.UsuarioRegistro),
                        new SqlParameter("@tipo", string.IsNullOrWhiteSpace(pagoGlobalBase.MetodoPago) ? (object)DBNull.Value : pagoGlobalBase.MetodoPago),
                        new SqlParameter("@valor", saldoSobrante),
                        new SqlParameter("@IdValidacionOrigen", pagoGlobalBase.IdValidacionOrigen > 0 ? (object)pagoGlobalBase.IdValidacionOrigen : DBNull.Value)));
            }
        }

        public int RegistrarPago(CobranzaPagoInput input)
        {
            ValidarEsquema();
            if (!EsquemaPagosCobranzaDisponible())
                throw new InvalidOperationException(ObtenerMensajeEsquemaPagos());

            ValidarEntradaPago(input);

            SincronizarDocumentos(true);

            int idVentaOrigen = 0;
            int idPago = 0;

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        idPago = RegistrarPago(connection, transaction, input, out idVentaOrigen);
                    }
                    catch
                    {
                        try { transaction.Rollback(); } catch { }
                        throw;
                    }
                    GestionTributaria.DevolucionLiquidacionService.ConfirmarOperacionFinanciera(transaction);
                }
            }

            ActualizarVentasDePagos(idVentaOrigen > 0 ? new[] { idVentaOrigen } : Enumerable.Empty<int>());
            return idPago;
        }

        private static void ActualizarVentasDePagos(IEnumerable<int> ventasAfectadas, int idUsuarioValidador = 0)
        {
            try { HttpRuntime.Cache.Remove(SyncCacheKey); } catch { }
            foreach (int ventaId in ventasAfectadas)
            {
                try
                {
                    AspxMvc.VentasFlujoService.ActualizarEstadoPago(ventaId);
                    GestionTributaria.OrdenesDevolucionesGestionService.AvanzarDesdeCobranzaSiPagada(ventaId, idUsuarioValidador);
                }
                catch { }
            }
        }

        private static void ValidarEntradaPago(CobranzaPagoInput input)
        {
            if (input == null)
                throw new ArgumentNullException("input");
            if (input.IdDocumentoCartera <= 0 || input.IdCliente <= 0)
                throw new InvalidOperationException("Seleccione un cliente y documento validos para registrar el pago.");
            if (input.MontoPagado <= 0)
                throw new InvalidOperationException("El monto del pago debe ser mayor a cero.");
            if (string.IsNullOrWhiteSpace(input.MetodoPago))
                throw new InvalidOperationException("Seleccione un metodo de pago.");

        }

        // Participa en la transaccion del proceso llamador; no sincroniza ni confirma por separado.
        internal int RegistrarPago(SqlConnection connection, SqlTransaction transaction, CobranzaPagoInput input, out int idVentaOrigen)
        {
            ValidarEntradaPago(input);
            idVentaOrigen = 0;
            int idPago = 0;
            decimal saldoActual = 0m;
            decimal montoPagadoActual = 0m;
            string estadoActual = string.Empty;
            string numeroDocumento = string.Empty;

            using (SqlCommand command = new SqlCommand(
                @"SELECT TOP 1 NumeroDocumento, MontoPagado, SaldoPendiente, EstadoCobranza,
                                   CASE WHEN OrigenDocumento = 'GTCLIENTESSERVICIOS' THEN ISNULL(IdOrigen, 0) ELSE 0 END AS IdVentaOrigen
                  FROM dbo.CobranzaDocumento WITH (UPDLOCK, ROWLOCK)
                  WHERE IdDocumentoCartera = @IdDocumentoCartera
                    AND IdCliente = @IdCliente", connection, transaction))
            {
                command.Parameters.Add(new SqlParameter("@IdDocumentoCartera", input.IdDocumentoCartera));
                command.Parameters.Add(new SqlParameter("@IdCliente", input.IdCliente));

                using (SqlDataReader reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                        throw new InvalidOperationException("No se encontro el documento seleccionado para registrar el pago.");

                    numeroDocumento = Convert.ToString(reader["NumeroDocumento"]);
                    montoPagadoActual = reader["MontoPagado"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["MontoPagado"]);
                    saldoActual = reader["SaldoPendiente"] == DBNull.Value ? 0m : Convert.ToDecimal(reader["SaldoPendiente"]);
                    estadoActual = Convert.ToString(reader["EstadoCobranza"]);
                    idVentaOrigen = Convert.ToInt32(reader["IdVentaOrigen"]);
                }
            }

            if (saldoActual <= 0)
                throw new InvalidOperationException("El documento seleccionado ya no tiene saldo pendiente.");
            GestionTributaria.DevolucionLiquidacionService.ExigirVentaSinRetencion(connection, transaction, idVentaOrigen);
            if (input.MontoPagado > saldoActual)
                throw new InvalidOperationException("El pago no puede superar el saldo pendiente del documento.");

            decimal nuevoMontoPagado = Math.Round(montoPagadoActual + input.MontoPagado, 2);
            decimal nuevoSaldo = Math.Round(saldoActual - input.MontoPagado, 2);
            if (nuevoSaldo < 0)
                nuevoSaldo = 0;

            string nuevoEstado = nuevoSaldo <= 0 ? "COBRADO_TOTAL" : "COBRADO_PARCIAL";
            string observacionGestion = string.IsNullOrWhiteSpace(input.Observacion)
                ? "Pago registrado desde modulo de cobranza."
                : input.Observacion.Trim();
            if (!string.IsNullOrWhiteSpace(input.Referencia))
                observacionGestion += " Ref: " + input.Referencia.Trim();

            idPago = EjecutarEscalarEntero(connection, transaction,
                @"INSERT INTO dbo.CobranzaPago
                    (IdDocumentoCartera, IdCliente, FechaPago, MontoPagado, MetodoPago, Referencia, Observacion, Estado, UsuarioRegistro, FechaRegistro, IdValidacionOrigen)
                  VALUES
                    (@IdDocumentoCartera, @IdCliente, @FechaPago, @MontoPagado, @MetodoPago, @Referencia, @Observacion, 'REGISTRADO', @UsuarioRegistro, GETDATE(), @IdValidacionOrigen);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                CrearParametros(
                    new SqlParameter("@IdDocumentoCartera", input.IdDocumentoCartera),
                    new SqlParameter("@IdCliente", input.IdCliente),
                    new SqlParameter("@FechaPago", input.FechaPago),
                    new SqlParameter("@MontoPagado", input.MontoPagado),
                    new SqlParameter("@MetodoPago", NullIfEmpty(input.MetodoPago)),
                    new SqlParameter("@Referencia", ValorNullable(input.Referencia)),
                    new SqlParameter("@Observacion", ValorNullable(input.Observacion)),
                    new SqlParameter("@UsuarioRegistro", ValorNullable(input.UsuarioRegistro)),
                    new SqlParameter("@IdValidacionOrigen", input.IdValidacionOrigen > 0 ? (object)input.IdValidacionOrigen : DBNull.Value)));

            int idComprobante = 0;
            if (!string.IsNullOrWhiteSpace(input.RutaArchivo))
            {
                idComprobante = EjecutarEscalarEntero(connection, transaction,
                    @"INSERT INTO dbo.CobranzaComprobante
                        (IdPago, NombreArchivo, RutaArchivo, TipoArchivo, TamanoBytes, UsuarioCarga, FechaCarga)
                      VALUES
                        (@IdPago, @NombreArchivo, @RutaArchivo, @TipoArchivo, @TamanoBytes, @UsuarioCarga, GETDATE());
                      SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    CrearParametros(
                        new SqlParameter("@IdPago", idPago),
                        new SqlParameter("@NombreArchivo", NullIfEmpty(input.NombreArchivo)),
                        new SqlParameter("@RutaArchivo", NullIfEmpty(input.RutaArchivo)),
                        new SqlParameter("@TipoArchivo", ValorNullable(input.TipoArchivo)),
                        new SqlParameter("@TamanoBytes", ValorNullable(input.TamanoBytes)),
                        new SqlParameter("@UsuarioCarga", ValorNullable(input.UsuarioRegistro))));
            }

            int documentosActualizados = EjecutarNonQuery(connection, transaction,
                @"UPDATE dbo.CobranzaDocumento
                  SET MontoPagado = @MontoPagadoNuevo,
                      SaldoPendiente = @SaldoPendienteNuevo,
                      EstadoCobranza = @EstadoCobranza,
                      FechaUltimaGestion = GETDATE(),
                      ResponsableCobranzaId = COALESCE(@ResponsableCobranzaId, ResponsableCobranzaId),
                      FechaActualizacion = GETDATE(),
                      UsuarioActualizacion = @UsuarioActualizacion
                  WHERE IdDocumentoCartera = @IdDocumentoCartera AND IdCliente=@IdCliente",
                CrearParametros(
                    new SqlParameter("@MontoPagadoNuevo", nuevoMontoPagado),
                    new SqlParameter("@SaldoPendienteNuevo", nuevoSaldo),
                    new SqlParameter("@EstadoCobranza", nuevoEstado),
                    new SqlParameter("@ResponsableCobranzaId", ValorNullable(input.UsuarioRegistro)),
                    new SqlParameter("@UsuarioActualizacion", ValorNullable(input.UsuarioRegistro)),
                    new SqlParameter("@IdDocumentoCartera", input.IdDocumentoCartera),
                    new SqlParameter("@IdCliente", input.IdCliente)));
            if (documentosActualizados != 1)
                throw new InvalidOperationException("La deuda cambió de propietario o ya no está disponible.");

            AplicarPagoACuotas(connection, transaction, input.IdDocumentoCartera, input.MontoPagado);

            int idGestion = EjecutarEscalarEntero(connection, transaction,
                @"INSERT INTO dbo.CobranzaGestion
                    (IdDocumentoCartera, IdCliente, TipoGestion, Resultado, Observacion, ProximaFechaGestion, EvidenciaUrl, UsuarioGestion, FechaGestion)
                  VALUES
                    (@IdDocumentoCartera, @IdCliente, 'REGISTRAR_PAGO', 'PAGO_CONFIRMADO', @Observacion, NULL, @EvidenciaUrl, @UsuarioGestion, GETDATE());
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                CrearParametros(
                    new SqlParameter("@IdDocumentoCartera", input.IdDocumentoCartera),
                    new SqlParameter("@IdCliente", input.IdCliente),
                    new SqlParameter("@Observacion", observacionGestion),
                    new SqlParameter("@EvidenciaUrl", ValorNullable(input.RutaArchivo)),
                    new SqlParameter("@UsuarioGestion", ValorNullable(input.UsuarioRegistro))));

            RegistrarBitacora(connection, transaction, "CobranzaPago", idPago, "CREAR", null,
                input.MetodoPago + " - " + input.MontoPagado.ToString("0.00"), input.UsuarioRegistro,
                input.Observacion, string.IsNullOrWhiteSpace(input.Referencia) ? string.Empty : "Referencia: " + input.Referencia.Trim() + ".");

            if (idComprobante > 0)
            {
                RegistrarBitacora(connection, transaction, "CobranzaComprobante", idComprobante, "CREAR", null,
                    input.NombreArchivo, input.UsuarioRegistro, input.RutaArchivo);
            }

            RegistrarBitacora(connection, transaction, "CobranzaDocumento", input.IdDocumentoCartera, "REGISTRAR_PAGO",
                estadoActual + " | saldo=" + saldoActual.ToString("0.00"),
                nuevoEstado + " | saldo=" + nuevoSaldo.ToString("0.00"),
                input.UsuarioRegistro,
                numeroDocumento);

            RegistrarBitacora(connection, transaction, "CobranzaGestion", idGestion, "CREAR", null,
                "REGISTRAR_PAGO - PAGO_CONFIRMADO", input.UsuarioRegistro, observacionGestion);

            return idPago;
        }

        public int GuardarGestion(CobranzaGestionInput input)
        {
            ValidarEsquema();
            ValidarGestion(input);
            SincronizarDocumentos(true);

            int idGestion = EjecutarEscalarEntero(
                @"INSERT INTO dbo.CobranzaGestion
                    (IdDocumentoCartera, IdCliente, TipoGestion, Resultado, Observacion, ProximaFechaGestion, EvidenciaUrl, UsuarioGestion, FechaGestion)
                  VALUES
                    (@IdDocumentoCartera, @IdCliente, @TipoGestion, @Resultado, @Observacion, @ProximaFechaGestion, @EvidenciaUrl, @UsuarioGestion, GETDATE());
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                CrearParametros(
                    new SqlParameter("@IdDocumentoCartera", ValorNullable(input.IdDocumentoCartera)),
                    new SqlParameter("@IdCliente", input.IdCliente),
                    new SqlParameter("@TipoGestion", NullIfEmpty(input.TipoGestion)),
                    new SqlParameter("@Resultado", NullIfEmpty(input.Resultado)),
                    new SqlParameter("@Observacion", ValorNullable(input.Observacion)),
                    new SqlParameter("@ProximaFechaGestion", ValorNullable(input.ProximaFechaGestion)),
                    new SqlParameter("@EvidenciaUrl", ValorNullable(input.EvidenciaUrl)),
                    new SqlParameter("@UsuarioGestion", ValorNullable(input.UsuarioGestion))));

            ActualizarDocumentoDespuesGestion(input);
            ActualizarEstadoServicioPorCobranza(input);
            RegistrarBitacora("CobranzaGestion", idGestion, "CREAR", null, input.TipoGestion + " - " + input.Resultado, input.UsuarioGestion, input.Observacion, string.Empty, true);
            RegistrarInteraccionGestionCliente360(idGestion, input);

            if (string.Equals(input.Resultado, "PROMESA_REGISTRADA", StringComparison.OrdinalIgnoreCase)
                && input.FechaPromesa.HasValue
                && input.MontoPrometido > 0)
            {
                GuardarPromesa(new CobranzaPromesaInput
                {
                    IdDocumentoCartera = input.IdDocumentoCartera,
                    IdCliente = input.IdCliente,
                    FechaPromesa = input.FechaPromesa.Value,
                    MontoPrometido = input.MontoPrometido,
                    Estado = "VIGENTE",
                    Observacion = input.Observacion,
                    UsuarioRegistro = input.UsuarioGestion
                });
            }

            if (string.Equals(input.TipoGestion, "ACUERDO", StringComparison.OrdinalIgnoreCase)
                && input.MontoAcuerdo > 0
                && input.NumeroCuotas > 0)
            {
                GuardarAcuerdo(new CobranzaAcuerdoInput
                {
                    IdDocumentoCartera = input.IdDocumentoCartera,
                    IdCliente = input.IdCliente,
                    MontoTotal = input.MontoAcuerdo,
                    MontoInicial = input.MontoInicial,
                    NumeroCuotas = input.NumeroCuotas,
                    FechaInicio = input.FechaPromesa ?? DateTime.Today,
                    Estado = "ACTIVO",
                    Observacion = input.Observacion,
                    UsuarioRegistro = input.UsuarioGestion
                });
            }

            if (input.FechaRecordatorio.HasValue && !string.IsNullOrWhiteSpace(input.AsuntoRecordatorio))
            {
                GuardarRecordatorio(new CobranzaRecordatorioInput
                {
                    IdDocumentoCartera = input.IdDocumentoCartera,
                    IdCliente = input.IdCliente,
                    FechaRecordatorio = input.FechaRecordatorio.Value,
                    Asunto = input.AsuntoRecordatorio,
                    Descripcion = input.Observacion,
                    Estado = "PENDIENTE",
                    UsuarioAsignado = input.UsuarioGestion,
                    UsuarioRegistro = input.UsuarioGestion,
                    OmitirInteraccionCliente360 = true
                });
            }

            return idGestion;
        }

        private void ValidarGestion(CobranzaGestionInput input)
        {
            if (input == null)
                throw new ArgumentNullException("input");
            if (input.IdCliente <= 0)
                throw new InvalidOperationException("Seleccione un cliente valido para registrar la gestion.");
            if (string.IsNullOrWhiteSpace(input.TipoGestion))
                throw new InvalidOperationException("Seleccione la accion de cobranza.");
            if (string.IsNullOrWhiteSpace(input.Resultado))
                throw new InvalidOperationException("Seleccione el resultado de la gestion.");

            string tipoGestion = input.TipoGestion.Trim().ToUpperInvariant();
            string resultado = input.Resultado.Trim().ToUpperInvariant();

            if (tipoGestion == "SUSPENSION")
            {
                if (resultado != "SUSPENDIDO_SERVICIO" && resultado != "CANCELADO_SERVICIO")
                    throw new InvalidOperationException("Para suspender o cancelar un servicio, seleccione el resultado SUSPENDIDO_SERVICIO o CANCELADO_SERVICIO.");
                if (string.IsNullOrWhiteSpace(input.Observacion))
                    throw new InvalidOperationException("Ingrese la observacion de cobranza para suspender o cancelar el servicio.");
            }

            if (resultado == "PROMESA_REGISTRADA")
            {
                if (!input.FechaPromesa.HasValue)
                    throw new InvalidOperationException("Ingrese la fecha de la promesa de pago.");
                if (input.MontoPrometido <= 0)
                    throw new InvalidOperationException("Ingrese un monto prometido mayor a cero.");
            }

            if (tipoGestion == "ACUERDO")
            {
                if (input.MontoAcuerdo <= 0)
                    throw new InvalidOperationException("Ingrese el monto total del acuerdo.");
                if (input.NumeroCuotas <= 0)
                    throw new InvalidOperationException("Ingrese un numero de cuotas valido.");
                if (input.MontoInicial < 0)
                    throw new InvalidOperationException("El monto inicial del acuerdo no puede ser negativo.");
                if (input.MontoInicial > input.MontoAcuerdo)
                    throw new InvalidOperationException("El monto inicial del acuerdo no puede superar el monto total.");
            }

            if (tipoGestion == "RECORDATORIO")
            {
                if (!input.FechaRecordatorio.HasValue)
                    throw new InvalidOperationException("Ingrese la fecha del recordatorio.");
                if (string.IsNullOrWhiteSpace(input.AsuntoRecordatorio))
                    throw new InvalidOperationException("Ingrese el asunto del recordatorio.");
            }
        }



        public int GuardarPromesa(CobranzaPromesaInput input)
        {
            ValidarEsquema();

            int idPromesa = EjecutarEscalarEntero(
                @"INSERT INTO dbo.CobranzaPromesaPago
                    (IdDocumentoCartera, IdCliente, FechaPromesa, MontoPrometido, Estado, Observacion, FechaCumplimiento, MotivoIncumplimiento, IdPromesaAnterior, UsuarioRegistro, FechaRegistro, Activo)
                  VALUES
                    (@IdDocumentoCartera, @IdCliente, @FechaPromesa, @MontoPrometido, @Estado, @Observacion, @FechaCumplimiento, @MotivoIncumplimiento, @IdPromesaAnterior, @UsuarioRegistro, GETDATE(), 1);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                CrearParametros(
                    new SqlParameter("@IdDocumentoCartera", ValorNullable(input.IdDocumentoCartera)),
                    new SqlParameter("@IdCliente", input.IdCliente),
                    new SqlParameter("@FechaPromesa", input.FechaPromesa),
                    new SqlParameter("@MontoPrometido", input.MontoPrometido),
                    new SqlParameter("@Estado", NullIfEmpty(input.Estado, "VIGENTE")),
                    new SqlParameter("@Observacion", ValorNullable(input.Observacion)),
                    new SqlParameter("@FechaCumplimiento", ValorNullable(input.FechaCumplimiento)),
                    new SqlParameter("@MotivoIncumplimiento", ValorNullable(input.MotivoIncumplimiento)),
                    new SqlParameter("@IdPromesaAnterior", ValorNullable(input.IdPromesaAnterior)),
                    new SqlParameter("@UsuarioRegistro", ValorNullable(input.UsuarioRegistro))));

            if (input.IdPromesaAnterior > 0)
            {
                EjecutarNonQuery(
                    "UPDATE dbo.CobranzaPromesaPago SET Estado = 'REPROGRAMADA', Activo = 0 WHERE IdPromesa = @IdPromesaAnterior",
                    CrearParametros(new SqlParameter("@IdPromesaAnterior", input.IdPromesaAnterior)));
            }

            if (input.IdDocumentoCartera > 0)
            {
                EjecutarNonQuery(
                    @"UPDATE dbo.CobranzaDocumento
                      SET EstadoCobranza = CASE WHEN @Estado = 'INCUMPLIDA' THEN 'PROMESA_INCUMPLIDA' ELSE 'PROMESA_ACTIVA' END,
                          FechaActualizacion = GETDATE(),
                          UsuarioActualizacion = @UsuarioActualizacion
                      WHERE IdDocumentoCartera = @IdDocumentoCartera",
                    CrearParametros(
                        new SqlParameter("@Estado", NullIfEmpty(input.Estado, "VIGENTE")),
                        new SqlParameter("@UsuarioActualizacion", ValorNullable(input.UsuarioRegistro)),
                        new SqlParameter("@IdDocumentoCartera", input.IdDocumentoCartera)));
            }

            RegistrarBitacora("CobranzaPromesaPago", idPromesa, "CREAR", null, input.Estado + " - " + input.MontoPrometido, input.UsuarioRegistro, input.Observacion);
            return idPromesa;
        }

        public int GuardarAcuerdo(CobranzaAcuerdoInput input)
        {
            ValidarEsquema();

            if (input == null)
                throw new InvalidOperationException("No se recibieron los datos del acuerdo de pago.");
            if (input.NumeroCuotas <= 0)
                throw new InvalidOperationException("Ingrese un numero de cuotas valido.");
            if (input.MontoInicial < 0)
                throw new InvalidOperationException("El monto inicial no puede ser negativo.");

            using (var connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (var transaction = connection.BeginTransaction())
                {
                    int venta = 0;
                    if (input.IdDocumentoCartera > 0)
                    {

                        using (var cmd = new SqlCommand(@"SELECT SaldoPendiente,
CASE WHEN OrigenDocumento='GTCLIENTESSERVICIOS' THEN ISNULL(IdOrigen,0) ELSE 0 END AS Venta
FROM dbo.CobranzaDocumento WITH(UPDLOCK,HOLDLOCK)
WHERE IdDocumentoCartera=@id AND IdCliente=@cliente AND Activo=1;", connection, transaction))
                        {
                            cmd.Parameters.AddWithValue("@id", input.IdDocumentoCartera);
                            cmd.Parameters.AddWithValue("@cliente", input.IdCliente);
                            using (var dr = cmd.ExecuteReader())
                            {
                                if (!dr.Read()) throw new InvalidOperationException("No se encontró saldo pendiente del cliente seleccionado.");
                                input.MontoTotal = Convert.ToDecimal(dr["SaldoPendiente"]);
                                venta = Convert.ToInt32(dr["Venta"]);
                            }
                        }
                        GestionTributaria.DevolucionLiquidacionService.ExigirVentaSinRetencion(connection, transaction, venta);
                    }
                    if (input.MontoTotal <= 0)
                        throw new InvalidOperationException("El documento seleccionado no tiene saldo pendiente para crear un acuerdo.");
                    if (input.MontoInicial > input.MontoTotal)
                        throw new InvalidOperationException("El monto inicial no puede superar el saldo total del documento.");

                    int idAcuerdo = EjecutarEscalarEntero(connection, transaction,
                        @"INSERT INTO dbo.CobranzaAcuerdoPago
                            (IdCliente, IdDocumentoCartera, MontoTotal, MontoInicial, NumeroCuotas, FechaInicio, Estado, Observacion, UsuarioRegistro, FechaRegistro, Activo)
                          VALUES
                            (@IdCliente, @IdDocumentoCartera, @MontoTotal, @MontoInicial, @NumeroCuotas, @FechaInicio, @Estado, @Observacion, @UsuarioRegistro, GETDATE(), 1);
                          SELECT CAST(SCOPE_IDENTITY() AS INT);",
                        CrearParametros(
                            new SqlParameter("@IdCliente", input.IdCliente),
                            new SqlParameter("@IdDocumentoCartera", ValorNullable(input.IdDocumentoCartera)),
                            new SqlParameter("@MontoTotal", input.MontoTotal),
                            new SqlParameter("@MontoInicial", input.MontoInicial),
                            new SqlParameter("@NumeroCuotas", input.NumeroCuotas),
                            new SqlParameter("@FechaInicio", input.FechaInicio),
                            new SqlParameter("@Estado", NullIfEmpty(input.Estado, "ACTIVO")),
                            new SqlParameter("@Observacion", ValorNullable(input.Observacion)),
                            new SqlParameter("@UsuarioRegistro", ValorNullable(input.UsuarioRegistro))));

                    decimal baseCuotas = input.MontoTotal - input.MontoInicial;
                    if (baseCuotas < 0)
                        baseCuotas = input.MontoTotal;

                    decimal valorCuota = input.NumeroCuotas <= 0 ? baseCuotas : Math.Round(baseCuotas / input.NumeroCuotas, 2);
                    DateTime fechaBase = input.FechaInicio;
                    for (int i = 1; i <= input.NumeroCuotas; i++)
                    {
                        decimal montoCuota = i == input.NumeroCuotas
                            ? Math.Round(baseCuotas - (valorCuota * (input.NumeroCuotas - 1)), 2)
                            : valorCuota;

                        EjecutarNonQuery(connection, transaction,
                            @"INSERT INTO dbo.CobranzaAcuerdoPagoCuota
                                (IdAcuerdo, NumeroCuota, FechaVencimiento, MontoCuota, PagoRecibido, Estado)
                              VALUES
                                (@IdAcuerdo, @NumeroCuota, @FechaVencimiento, @MontoCuota, 0, 'PENDIENTE')",
                            CrearParametros(
                                new SqlParameter("@IdAcuerdo", idAcuerdo),
                                new SqlParameter("@NumeroCuota", i),
                                new SqlParameter("@FechaVencimiento", fechaBase.AddMonths(i - 1)),
                                new SqlParameter("@MontoCuota", montoCuota)));
                    }

                    if (input.IdDocumentoCartera > 0)
                    {
                        if (input.MontoInicial > 0)
                        {
                            int idPagoInicial = EjecutarEscalarEntero(connection, transaction,
                                @"INSERT INTO dbo.CobranzaPago
                                    (IdDocumentoCartera, IdCliente, FechaPago, MontoPagado, MetodoPago, Referencia, Observacion, Estado, UsuarioRegistro, FechaRegistro)
                                  VALUES
                                    (@IdDocumentoCartera, @IdCliente, @FechaPago, @MontoPagado, 'ACUERDO_INICIAL', @Referencia, @Observacion, 'REGISTRADO', @UsuarioRegistro, GETDATE());
                                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                                CrearParametros(
                                    new SqlParameter("@IdDocumentoCartera", input.IdDocumentoCartera),
                                    new SqlParameter("@IdCliente", input.IdCliente),
                                    new SqlParameter("@FechaPago", input.FechaInicio),
                                    new SqlParameter("@MontoPagado", input.MontoInicial),
                                    new SqlParameter("@Referencia", "ACUERDO-" + idAcuerdo),
                                    new SqlParameter("@Observacion", "Pago inicial del acuerdo #" + idAcuerdo + "."),
                                    new SqlParameter("@UsuarioRegistro", ValorNullable(input.UsuarioRegistro))));

                            RegistrarBitacora(connection, transaction,"CobranzaPago", idPagoInicial, "CREAR", null,
                                "ACUERDO_INICIAL - " + input.MontoInicial.ToString("N2"), input.UsuarioRegistro,
                                "Pago inicial del acuerdo #" + idAcuerdo + ".");
                        }

                        EjecutarNonQuery(connection, transaction,
                            @"UPDATE dbo.CobranzaDocumento
                              SET EstadoCobranza = 'ACUERDO_ACTIVO',
                                  FechaActualizacion = GETDATE(),
                                  UsuarioActualizacion = @UsuarioActualizacion
                              WHERE IdDocumentoCartera = @IdDocumentoCartera",
                            CrearParametros(
                                new SqlParameter("@UsuarioActualizacion", ValorNullable(input.UsuarioRegistro)),
                                new SqlParameter("@IdDocumentoCartera", input.IdDocumentoCartera)));
                    }

                    RegistrarBitacora(connection, transaction,"CobranzaAcuerdoPago", idAcuerdo, "CREAR", null,
                        input.Estado + " - " + input.MontoTotal, input.UsuarioRegistro, input.Observacion, input.NumeroCuotas + " cuota(s).");
                    if (venta > 0)
                    {
                        RecalcularSaldoVenta(connection, transaction, venta);
                        VentasFlujoService.ActualizarEstadoPago(connection, transaction, venta);
                    }
                    GestionTributaria.DevolucionLiquidacionService.ConfirmarOperacionFinanciera(transaction);
                    InvalidarSincronizacionOrdenes();
                    return idAcuerdo;
                }
            }
        }

        public int GuardarRecordatorio(CobranzaRecordatorioInput input)
        {
            ValidarEsquema();

            if (EsquemaRecordatoriosAutomaticosDisponible())
            {
                int idRecordatorioAutomatico = EjecutarEscalarEntero(
                    @"INSERT INTO dbo.CobranzaRecordatorio
                        (IdCliente, IdDocumentoCartera, FechaRecordatorio, Asunto, Descripcion, Estado, UsuarioAsignado, UsuarioRegistro, FechaRegistro, Activo, EsAutomatico, CodigoRegla, Prioridad, EntidadOrigen, IdEntidadOrigen)
                      VALUES
                        (@IdCliente, @IdDocumentoCartera, @FechaRecordatorio, @Asunto, @Descripcion, @Estado, @UsuarioAsignado, @UsuarioRegistro, GETDATE(), 1, @EsAutomatico, @CodigoRegla, @Prioridad, @EntidadOrigen, @IdEntidadOrigen);
                      SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    CrearParametros(
                        new SqlParameter("@IdCliente", input.IdCliente),
                        new SqlParameter("@IdDocumentoCartera", ValorNullable(input.IdDocumentoCartera)),
                        new SqlParameter("@FechaRecordatorio", input.FechaRecordatorio),
                        new SqlParameter("@Asunto", NullIfEmpty(input.Asunto)),
                        new SqlParameter("@Descripcion", ValorNullable(input.Descripcion)),
                        new SqlParameter("@Estado", NullIfEmpty(input.Estado, "PENDIENTE")),
                        new SqlParameter("@UsuarioAsignado", ValorNullable(input.UsuarioAsignado)),
                        new SqlParameter("@UsuarioRegistro", ValorNullable(input.UsuarioRegistro)),
                        new SqlParameter("@EsAutomatico", input.EsAutomatico),
                        new SqlParameter("@CodigoRegla", ValorNullable(input.CodigoRegla)),
                        new SqlParameter("@Prioridad", ValorNullable(input.Prioridad)),
                        new SqlParameter("@EntidadOrigen", ValorNullable(input.EntidadOrigen)),
                        new SqlParameter("@IdEntidadOrigen", ValorNullable(input.IdEntidadOrigen))));

                bool omitirActividad = input.OmitirInteraccionCliente360 || !input.EsAutomatico;
                RegistrarBitacora("CobranzaRecordatorio", idRecordatorioAutomatico, "CREAR", null, input.Asunto, input.UsuarioRegistro, input.Descripcion, string.Empty, omitirActividad);
                if (!input.OmitirInteraccionCliente360 && !input.EsAutomatico)
                    RegistrarInteraccionRecordatorioCliente360(idRecordatorioAutomatico, input);
                return idRecordatorioAutomatico;
            }

            int idRecordatorio = EjecutarEscalarEntero(
                @"INSERT INTO dbo.CobranzaRecordatorio
                    (IdCliente, IdDocumentoCartera, FechaRecordatorio, Asunto, Descripcion, Estado, UsuarioAsignado, UsuarioRegistro, FechaRegistro, Activo)
                  VALUES
                    (@IdCliente, @IdDocumentoCartera, @FechaRecordatorio, @Asunto, @Descripcion, @Estado, @UsuarioAsignado, @UsuarioRegistro, GETDATE(), 1);
                  SELECT CAST(SCOPE_IDENTITY() AS INT);",
                CrearParametros(
                    new SqlParameter("@IdCliente", input.IdCliente),
                    new SqlParameter("@IdDocumentoCartera", ValorNullable(input.IdDocumentoCartera)),
                    new SqlParameter("@FechaRecordatorio", input.FechaRecordatorio),
                    new SqlParameter("@Asunto", NullIfEmpty(input.Asunto)),
                    new SqlParameter("@Descripcion", ValorNullable(input.Descripcion)),
                    new SqlParameter("@Estado", NullIfEmpty(input.Estado, "PENDIENTE")),
                    new SqlParameter("@UsuarioAsignado", ValorNullable(input.UsuarioAsignado)),
                    new SqlParameter("@UsuarioRegistro", ValorNullable(input.UsuarioRegistro))));

            bool omitirActividadLegacy = input.OmitirInteraccionCliente360 || !input.EsAutomatico;
            RegistrarBitacora("CobranzaRecordatorio", idRecordatorio, "CREAR", null, input.Asunto, input.UsuarioRegistro, input.Descripcion, string.Empty, omitirActividadLegacy);
            if (!input.OmitirInteraccionCliente360 && !input.EsAutomatico)
                RegistrarInteraccionRecordatorioCliente360(idRecordatorio, input);
            return idRecordatorio;
        }

        public void ActualizarEstadoPromesa(int idPromesa, string estado, string motivo, int usuarioId)
        {
            ValidarEsquema();
            EjecutarNonQuery(
                @"UPDATE dbo.CobranzaPromesaPago
                  SET Estado = @Estado,
                      MotivoIncumplimiento = @Motivo,
                      FechaCumplimiento = CASE WHEN @Estado = 'CUMPLIDA' THEN GETDATE() ELSE FechaCumplimiento END
                  WHERE IdPromesa = @IdPromesa",
                CrearParametros(
                    new SqlParameter("@Estado", NullIfEmpty(estado)),
                    new SqlParameter("@Motivo", ValorNullable(motivo)),
                    new SqlParameter("@IdPromesa", idPromesa)));
            RegistrarBitacora("CobranzaPromesaPago", idPromesa, "CAMBIO_ESTADO", null, estado, usuarioId, motivo);
        }

        public void ActualizarEstadoRecordatorio(int idRecordatorio, string estado, int usuarioId)
        {
            ValidarEsquema();
            EjecutarNonQuery(
                "UPDATE dbo.CobranzaRecordatorio SET Estado = @Estado WHERE IdRecordatorio = @IdRecordatorio",
                CrearParametros(
                    new SqlParameter("@Estado", NullIfEmpty(estado)),
                    new SqlParameter("@IdRecordatorio", idRecordatorio)));
            RegistrarBitacora("CobranzaRecordatorio", idRecordatorio, "CAMBIO_ESTADO", null, estado, usuarioId, null);
        }

        private int GenerarAlertasPromesaHoy(int usuarioSistema, int diasReferencia, string prioridad, TimeSpan? hora, PlantillaRecordatorio plantilla)
        {
            DataTable promesas = EjecutarTabla(
                @"SELECT
                    p.IdPromesa,
                    p.IdCliente,
                    p.IdDocumentoCartera,
                    p.FechaPromesa,
                    p.MontoPrometido,
                    ISNULL(cli.nombreRazonSocial, '') AS Cliente,
                    ISNULL(doc.NumeroDocumento, '') AS NumeroDocumento,
                    ISNULL(doc.SaldoPendiente, 0) AS SaldoPendiente,
                    ISNULL(doc.ResponsableCobranzaId, 0) AS ResponsableCobranzaId
                  FROM dbo.CobranzaPromesaPago p
                  LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                  LEFT JOIN dbo.CLIENTES cli ON cli.codCliente = p.IdCliente
                  WHERE p.Activo = 1
                    AND p.Estado IN ('PENDIENTE', 'VIGENTE')
                    AND CAST(p.FechaPromesa AS DATE) = DATEADD(DAY, @DiasReferencia, CAST(GETDATE() AS DATE))",
                CrearParametros(new SqlParameter("@DiasReferencia", diasReferencia)));

            int generados = 0;
            foreach (DataRow row in promesas.Rows)
            {
                DateTime fechaBase = Convert.ToDateTime(row["FechaPromesa"]);
                DateTime fechaRecordatorio = ConstruirFechaRecordatorio(fechaBase, hora);
                string asunto = ConstruirTextoPlantilla(plantilla.Asunto, row);
                string descripcion = ConstruirTextoPlantilla(plantilla.Cuerpo, row);
                if (CrearRecordatorioAutomaticoSiNoExiste(new CobranzaRecordatorioInput
                {
                    IdCliente = Convert.ToInt32(row["IdCliente"]),
                    IdDocumentoCartera = row["IdDocumentoCartera"] == DBNull.Value ? 0 : Convert.ToInt32(row["IdDocumentoCartera"]),
                    FechaRecordatorio = fechaRecordatorio,
                    Asunto = asunto,
                    Descripcion = descripcion,
                    Estado = "PENDIENTE",
                    UsuarioAsignado = row["ResponsableCobranzaId"] == DBNull.Value ? usuarioSistema : Convert.ToInt32(row["ResponsableCobranzaId"]),
                    UsuarioRegistro = usuarioSistema,
                    EsAutomatico = true,
                    CodigoRegla = "PROMESA_HOY",
                    Prioridad = prioridad,
                    EntidadOrigen = "CobranzaPromesaPago",
                    IdEntidadOrigen = Convert.ToInt32(row["IdPromesa"])
                }))
                    generados++;
            }

            return generados;
        }

        private int GenerarAlertasPromesaIncumplida(int usuarioSistema, string prioridad, TimeSpan? hora, PlantillaRecordatorio plantilla)
        {
            DataTable promesas = EjecutarTabla(
                @"SELECT
                    p.IdPromesa,
                    p.IdCliente,
                    p.IdDocumentoCartera,
                    p.FechaPromesa,
                    p.MontoPrometido,
                    ISNULL(cli.nombreRazonSocial, '') AS Cliente,
                    ISNULL(doc.NumeroDocumento, '') AS NumeroDocumento,
                    ISNULL(doc.SaldoPendiente, 0) AS SaldoPendiente,
                    ISNULL(doc.ResponsableCobranzaId, 0) AS ResponsableCobranzaId
                  FROM dbo.CobranzaPromesaPago p
                  LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = p.IdDocumentoCartera
                  LEFT JOIN dbo.CLIENTES cli ON cli.codCliente = p.IdCliente
                  WHERE p.Activo = 1
                    AND p.Estado = 'INCUMPLIDA'",
                null);

            int generados = 0;
            foreach (DataRow row in promesas.Rows)
            {
                DateTime fechaBase = row["FechaPromesa"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(row["FechaPromesa"]);
                DateTime fechaRecordatorio = ConstruirFechaRecordatorio(DateTime.Today > fechaBase ? DateTime.Today : fechaBase, hora);
                if (CrearRecordatorioAutomaticoSiNoExiste(new CobranzaRecordatorioInput
                {
                    IdCliente = Convert.ToInt32(row["IdCliente"]),
                    IdDocumentoCartera = row["IdDocumentoCartera"] == DBNull.Value ? 0 : Convert.ToInt32(row["IdDocumentoCartera"]),
                    FechaRecordatorio = fechaRecordatorio,
                    Asunto = ConstruirTextoPlantilla(plantilla.Asunto, row),
                    Descripcion = ConstruirTextoPlantilla(plantilla.Cuerpo, row),
                    Estado = "PENDIENTE",
                    UsuarioAsignado = row["ResponsableCobranzaId"] == DBNull.Value ? usuarioSistema : Convert.ToInt32(row["ResponsableCobranzaId"]),
                    UsuarioRegistro = usuarioSistema,
                    EsAutomatico = true,
                    CodigoRegla = "PROMESA_INCUMPLIDA",
                    Prioridad = prioridad,
                    EntidadOrigen = "CobranzaPromesaPago",
                    IdEntidadOrigen = Convert.ToInt32(row["IdPromesa"])
                }))
                    generados++;
            }

            return generados;
        }

        private int GenerarAlertasFacturaProxima(int usuarioSistema, int diasReferencia, string prioridad, TimeSpan? hora, PlantillaRecordatorio plantilla)
        {
            DataTable cartera = EjecutarTabla(
                @"SELECT
                    d.IdDocumentoCartera,
                    d.IdCliente,
                    d.FechaVencimiento,
                    d.SaldoPendiente,
                    d.ResponsableCobranzaId,
                    ISNULL(cli.nombreRazonSocial, '') AS Cliente,
                    ISNULL(d.NumeroDocumento, '') AS NumeroDocumento
                  FROM dbo.CobranzaDocumento d
                  INNER JOIN dbo.CLIENTES cli ON cli.codCliente = d.IdCliente
                  WHERE d.Activo = 1
                    AND d.SaldoPendiente > 0
                    AND d.FechaVencimiento IS NOT NULL
                    AND DATEDIFF(DAY, CAST(GETDATE() AS DATE), d.FechaVencimiento) = @DiasReferencia",
                CrearParametros(new SqlParameter("@DiasReferencia", diasReferencia)));

            int generados = 0;
            foreach (DataRow row in cartera.Rows)
            {
                DateTime fechaBase = Convert.ToDateTime(row["FechaVencimiento"]);
                if (CrearRecordatorioAutomaticoSiNoExiste(new CobranzaRecordatorioInput
                {
                    IdCliente = Convert.ToInt32(row["IdCliente"]),
                    IdDocumentoCartera = Convert.ToInt32(row["IdDocumentoCartera"]),
                    FechaRecordatorio = ConstruirFechaRecordatorio(DateTime.Today, hora),
                    Asunto = ConstruirTextoPlantilla(plantilla.Asunto, row),
                    Descripcion = ConstruirTextoPlantilla(plantilla.Cuerpo, row),
                    Estado = "PENDIENTE",
                    UsuarioAsignado = row["ResponsableCobranzaId"] == DBNull.Value ? usuarioSistema : Convert.ToInt32(row["ResponsableCobranzaId"]),
                    UsuarioRegistro = usuarioSistema,
                    EsAutomatico = true,
                    CodigoRegla = "FACTURA_PROXIMA",
                    Prioridad = prioridad,
                    EntidadOrigen = "CobranzaDocumento",
                    IdEntidadOrigen = Convert.ToInt32(row["IdDocumentoCartera"])
                }))
                    generados++;
            }

            return generados;
        }

        private int GenerarAlertasSinGestion(int usuarioSistema, int diasReferencia, string prioridad, TimeSpan? hora, PlantillaRecordatorio plantilla)
        {
            DataTable cartera = EjecutarTabla(
                @"SELECT
                    d.IdDocumentoCartera,
                    d.IdCliente,
                    d.FechaUltimaGestion,
                    d.SaldoPendiente,
                    d.ResponsableCobranzaId,
                    d.FechaVencimiento,
                    ISNULL(cli.nombreRazonSocial, '') AS Cliente,
                    ISNULL(d.NumeroDocumento, '') AS NumeroDocumento
                  FROM dbo.CobranzaDocumento d
                  INNER JOIN dbo.CLIENTES cli ON cli.codCliente = d.IdCliente
                  WHERE d.Activo = 1
                    AND d.SaldoPendiente > 0
                    AND (d.FechaUltimaGestion IS NULL OR DATEDIFF(DAY, d.FechaUltimaGestion, GETDATE()) >= @DiasReferencia)",
                CrearParametros(new SqlParameter("@DiasReferencia", diasReferencia)));

            int generados = 0;
            foreach (DataRow row in cartera.Rows)
            {
                if (CrearRecordatorioAutomaticoSiNoExiste(new CobranzaRecordatorioInput
                {
                    IdCliente = Convert.ToInt32(row["IdCliente"]),
                    IdDocumentoCartera = Convert.ToInt32(row["IdDocumentoCartera"]),
                    FechaRecordatorio = ConstruirFechaRecordatorio(DateTime.Today, hora),
                    Asunto = ConstruirTextoPlantilla(plantilla.Asunto, row),
                    Descripcion = ConstruirTextoPlantilla(plantilla.Cuerpo, row),
                    Estado = "PENDIENTE",
                    UsuarioAsignado = row["ResponsableCobranzaId"] == DBNull.Value ? usuarioSistema : Convert.ToInt32(row["ResponsableCobranzaId"]),
                    UsuarioRegistro = usuarioSistema,
                    EsAutomatico = true,
                    CodigoRegla = "SIN_GESTION",
                    Prioridad = prioridad,
                    EntidadOrigen = "CobranzaDocumento",
                    IdEntidadOrigen = Convert.ToInt32(row["IdDocumentoCartera"])
                }))
                    generados++;
            }

            return generados;
        }

        private int GenerarAlertasAcuerdoProximo(int usuarioSistema, int diasReferencia, string prioridad, TimeSpan? hora, PlantillaRecordatorio plantilla)
        {
            DataTable cuotas = EjecutarTabla(
                @"SELECT
                    c.IdCuota,
                    a.IdAcuerdo,
                    a.IdCliente,
                    a.IdDocumentoCartera,
                    c.FechaVencimiento,
                    c.MontoCuota AS MontoPrometido,
                    ISNULL(doc.ResponsableCobranzaId, 0) AS ResponsableCobranzaId,
                    ISNULL(doc.NumeroDocumento, '') AS NumeroDocumento,
                    ISNULL(doc.SaldoPendiente, 0) AS SaldoPendiente,
                    ISNULL(cli.nombreRazonSocial, '') AS Cliente
                  FROM dbo.CobranzaAcuerdoPagoCuota c
                  INNER JOIN dbo.CobranzaAcuerdoPago a ON a.IdAcuerdo = c.IdAcuerdo
                  LEFT JOIN dbo.CobranzaDocumento doc ON doc.IdDocumentoCartera = a.IdDocumentoCartera
                  LEFT JOIN dbo.CLIENTES cli ON cli.codCliente = a.IdCliente
                  WHERE a.Activo = 1
                    AND a.Estado = 'ACTIVO'
                    AND c.Estado = 'PENDIENTE'
                    AND DATEDIFF(DAY, CAST(GETDATE() AS DATE), c.FechaVencimiento) = @DiasReferencia",
                CrearParametros(new SqlParameter("@DiasReferencia", diasReferencia)));

            int generados = 0;
            foreach (DataRow row in cuotas.Rows)
            {
                if (CrearRecordatorioAutomaticoSiNoExiste(new CobranzaRecordatorioInput
                {
                    IdCliente = Convert.ToInt32(row["IdCliente"]),
                    IdDocumentoCartera = row["IdDocumentoCartera"] == DBNull.Value ? 0 : Convert.ToInt32(row["IdDocumentoCartera"]),
                    FechaRecordatorio = ConstruirFechaRecordatorio(DateTime.Today, hora),
                    Asunto = ConstruirTextoPlantilla(plantilla.Asunto, row),
                    Descripcion = ConstruirTextoPlantilla(plantilla.Cuerpo, row),
                    Estado = "PENDIENTE",
                    UsuarioAsignado = row["ResponsableCobranzaId"] == DBNull.Value ? usuarioSistema : Convert.ToInt32(row["ResponsableCobranzaId"]),
                    UsuarioRegistro = usuarioSistema,
                    EsAutomatico = true,
                    CodigoRegla = "ACUERDO_PROXIMO",
                    Prioridad = prioridad,
                    EntidadOrigen = "CobranzaAcuerdoPagoCuota",
                    IdEntidadOrigen = Convert.ToInt32(row["IdCuota"])
                }))
                    generados++;
            }

            return generados;
        }

        private bool CrearRecordatorioAutomaticoSiNoExiste(CobranzaRecordatorioInput input)
        {
            if (input == null || string.IsNullOrWhiteSpace(input.CodigoRegla) || !EsquemaRecordatoriosAutomaticosDisponible())
                return false;

            object existente = EjecutarEscalar(
                @"SELECT TOP 1 1
                  FROM dbo.CobranzaRecordatorio
                  WHERE Activo = 1
                    AND EsAutomatico = 1
                    AND CodigoRegla = @CodigoRegla
                    AND ISNULL(EntidadOrigen, '') = @EntidadOrigen
                    AND ISNULL(IdEntidadOrigen, 0) = @IdEntidadOrigen
                    AND
                    (
                        Estado = 'PENDIENTE'
                        OR (Estado = 'COMPLETADO' AND CAST(FechaRecordatorio AS DATE) = @FechaRecordatorio)
                    )",
                CrearParametros(
                    new SqlParameter("@CodigoRegla", input.CodigoRegla),
                    new SqlParameter("@EntidadOrigen", NullIfEmpty(input.EntidadOrigen)),
                    new SqlParameter("@IdEntidadOrigen", input.IdEntidadOrigen),
                    new SqlParameter("@FechaRecordatorio", input.FechaRecordatorio.Date)));

            if (existente != null)
                return false;

            GuardarRecordatorio(input);
            return true;
        }

        private PlantillaRecordatorio ObtenerPlantillaRecordatorio(string codigoPlantilla)
        {
            PlantillaRecordatorio plantilla = new PlantillaRecordatorio
            {
                Asunto = codigoPlantilla,
                Cuerpo = codigoPlantilla
            };

            if (!EsquemaRecordatoriosAutomaticosDisponible())
                return plantilla;

            DataTable table = EjecutarTabla(
                @"SELECT TOP 1 Asunto, Cuerpo
                  FROM dbo.CobranzaPlantillaCorreo
                  WHERE Activo = 1
                    AND CodigoPlantilla = @CodigoPlantilla",
                CrearParametros(new SqlParameter("@CodigoPlantilla", codigoPlantilla)));

            if (table.Rows.Count == 0)
                return plantilla;

            plantilla.Asunto = Convert.ToString(table.Rows[0]["Asunto"]);
            plantilla.Cuerpo = Convert.ToString(table.Rows[0]["Cuerpo"]);
            return plantilla;
        }

        private static TimeSpan? LeerHora(object valor)
        {
            if (valor == null || valor == DBNull.Value)
                return null;

            TimeSpan hora;
            if (TimeSpan.TryParse(Convert.ToString(valor), out hora))
                return hora;

            return null;
        }

        private static DateTime ConstruirFechaRecordatorio(DateTime fechaBase, TimeSpan? hora)
        {
            DateTime fecha = fechaBase.Date;
            if (hora.HasValue)
                fecha = fecha.Add(hora.Value);
            else
                fecha = fecha.AddHours(8);
            return fecha;
        }

        private static string ConstruirTextoPlantilla(string plantilla, DataRow row)
        {
            string texto = string.IsNullOrWhiteSpace(plantilla) ? string.Empty : plantilla;
            texto = texto.Replace("{CLIENTE}", LeerTexto(row, "Cliente"));
            texto = texto.Replace("{DOCUMENTO}", LeerTexto(row, "NumeroDocumento"));
            texto = texto.Replace("{MONTO}", LeerDecimal(row, "MontoPrometido").ToString("N2"));
            texto = texto.Replace("{SALDO}", LeerDecimal(row, "SaldoPendiente").ToString("N2"));
            texto = texto.Replace("{FECHA}", LeerFechaTexto(row));
            return texto;
        }

        private static string LeerFechaTexto(DataRow row)
        {
            DateTime fecha;
            string[] columnas = { "FechaPromesa", "FechaVencimiento", "FechaUltimaGestion", "FechaRecordatorio" };
            foreach (string columna in columnas)
            {
                if (!row.Table.Columns.Contains(columna) || row[columna] == DBNull.Value)
                    continue;

                if (DateTime.TryParse(Convert.ToString(row[columna]), out fecha))
                    return fecha.ToString("dd/MM/yyyy");
            }

            return DateTime.Today.ToString("dd/MM/yyyy");
        }

        private static string LeerTexto(DataRow row, string columna)
        {
            if (row == null || !row.Table.Columns.Contains(columna) || row[columna] == DBNull.Value)
                return string.Empty;

            return Convert.ToString(row[columna]).Trim();
        }

        private static decimal LeerDecimal(DataRow row, string columna)
        {
            if (row == null || !row.Table.Columns.Contains(columna) || row[columna] == DBNull.Value)
                return 0m;

            decimal valor;
            decimal.TryParse(Convert.ToString(row[columna]), out valor);
            return valor;
        }

        private void ActualizarDocumentoDespuesGestion(CobranzaGestionInput input)
        {
            if (input.IdDocumentoCartera <= 0)
                return;

            EjecutarNonQuery(
                @"UPDATE dbo.CobranzaDocumento
                  SET FechaUltimaGestion = GETDATE(),
                      ResponsableCobranzaId = COALESCE(@ResponsableCobranzaId, ResponsableCobranzaId),
                      EstadoCobranza =
                        CASE
                            WHEN @Resultado = 'PAGO_CONFIRMADO' AND SaldoPendiente <= 0 THEN 'COBRADO_TOTAL'
                            WHEN @Resultado = 'PAGO_CONFIRMADO' THEN 'COBRADO_PARCIAL'
                            WHEN @Resultado = 'DISPUTA' THEN 'DISPUTA'
                            WHEN @Resultado = 'PROMESA_REGISTRADA' THEN 'PROMESA_ACTIVA'
                            WHEN @Resultado = 'SUSPENDIDO_SERVICIO' THEN 'SUSPENDIDO'
                            WHEN @Resultado = 'CANCELADO_SERVICIO' THEN 'CANCELADO'
                            ELSE CASE WHEN EstadoCobranza = 'PENDIENTE' THEN 'EN_GESTION' ELSE EstadoCobranza END
                        END,
                      FechaActualizacion = GETDATE(),
                      UsuarioActualizacion = @UsuarioActualizacion
                  WHERE IdDocumentoCartera = @IdDocumentoCartera",
                CrearParametros(
                    new SqlParameter("@ResponsableCobranzaId", ValorNullable(input.UsuarioGestion)),
                    new SqlParameter("@Resultado", NullIfEmpty(input.Resultado)),
                    new SqlParameter("@UsuarioActualizacion", ValorNullable(input.UsuarioGestion)),
                    new SqlParameter("@IdDocumentoCartera", input.IdDocumentoCartera)));
        }

        private void ActualizarEstadoServicioPorCobranza(CobranzaGestionInput input)
        {
            if (input == null || input.IdDocumentoCartera <= 0 || !string.Equals(input.TipoGestion, "SUSPENSION", StringComparison.OrdinalIgnoreCase))
                return;

            string estadoServicio;
            string estadoCobranza;
            if (string.Equals(input.Resultado, "SUSPENDIDO_SERVICIO", StringComparison.OrdinalIgnoreCase))
            {
                estadoServicio = "SUSPENDIDO";
                estadoCobranza = "SUSPENDIDO";
            }
            else if (string.Equals(input.Resultado, "CANCELADO_SERVICIO", StringComparison.OrdinalIgnoreCase))
            {
                estadoServicio = "CANCELADO";
                estadoCobranza = "CANCELADO";
            }
            else
            {
                return;
            }

            DataTable origen = EjecutarTabla(
                @"SELECT TOP 1 IdOrigen, NumeroDocumento
                  FROM dbo.CobranzaDocumento
                  WHERE IdDocumentoCartera = @IdDocumentoCartera
                    AND OrigenDocumento = 'GTCLIENTESSERVICIOS'",
                CrearParametros(new SqlParameter("@IdDocumentoCartera", input.IdDocumentoCartera)));

            if (origen.Rows.Count == 0)
                return;

            int idOrigen = origen.Rows[0]["IdOrigen"] == DBNull.Value ? 0 : Convert.ToInt32(origen.Rows[0]["IdOrigen"]);
            if (idOrigen <= 0)
                return;

            EjecutarNonQuery(
                @"UPDATE dbo.GTCLIENTESSERVICIOS
                  SET estadoAprobado = @EstadoServicio,
                      observacionCoordinador = @Observacion,
                      fechaObsAnalisis = GETDATE(),
                      observacionAnalisis = @Observacion
                  WHERE sec = @IdOrigen",
                CrearParametros(
                    new SqlParameter("@EstadoServicio", estadoServicio),
                    new SqlParameter("@Observacion", ValorNullable(input.Observacion)),
                    new SqlParameter("@IdOrigen", idOrigen)));

            EjecutarNonQuery(
                @"UPDATE dbo.CobranzaDocumento
                  SET EstadoCobranza = @EstadoCobranza,
                      FechaUltimaGestion = GETDATE(),
                      FechaActualizacion = GETDATE(),
                      UsuarioActualizacion = @UsuarioActualizacion
                  WHERE IdDocumentoCartera = @IdDocumentoCartera",
                CrearParametros(
                    new SqlParameter("@EstadoCobranza", estadoCobranza),
                    new SqlParameter("@UsuarioActualizacion", ValorNullable(input.UsuarioGestion)),
                    new SqlParameter("@IdDocumentoCartera", input.IdDocumentoCartera)));

            RegistrarBitacora("GTCLIENTESSERVICIOS", idOrigen, "CAMBIO_ESTADO", null, estadoServicio, input.UsuarioGestion, input.Observacion);
        }

        private static void AplicarEstadosOperativosCobranza(SqlConnection connection, SqlTransaction transaction)
        {
            EjecutarNonQuery(
                connection,
                transaction,
                @"UPDATE doc
                  SET doc.EstadoCobranza =
                        CASE
                            WHEN UPPER(ISNULL(serv.estadoAprobado, '')) LIKE 'SUSPEND%' THEN 'SUSPENDIDO'
                            WHEN UPPER(ISNULL(serv.estadoAprobado, '')) LIKE 'CANCEL%' THEN 'CANCELADO'
                            ELSE doc.EstadoCobranza
                        END,
                      doc.FechaActualizacion = GETDATE()
                  FROM dbo.CobranzaDocumento doc
                  INNER JOIN dbo.GTCLIENTESSERVICIOS serv
                    ON doc.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                   AND doc.IdOrigen = serv.sec
                  WHERE doc.Activo = 1
                    AND ISNULL(serv.estado, '') <> 'ELIMINADO'
                    AND (
                        UPPER(ISNULL(serv.estadoAprobado, '')) LIKE 'SUSPEND%'
                        OR UPPER(ISNULL(serv.estadoAprobado, '')) LIKE 'CANCEL%'
                    )",
                null);
        }

        private static void AplicarPagoACuotas(SqlConnection connection, SqlTransaction transaction, int idDocumentoCartera, decimal montoPago)
        {
            EjecutarNonQuery(connection, transaction,
                @";WITH CuotasPendientes AS
                  (
                      SELECT c.IdCuota,
                             CAST(c.MontoCuota - ISNULL(c.PagoRecibido, 0) AS DECIMAL(18,2)) AS SaldoCuota,
                             CAST(ISNULL(SUM(c.MontoCuota - ISNULL(c.PagoRecibido, 0)) OVER
                                 (ORDER BY c.FechaVencimiento, c.NumeroCuota ROWS BETWEEN UNBOUNDED PRECEDING AND 1 PRECEDING), 0) AS DECIMAL(18,2)) AS AcumuladoAnterior
                      FROM dbo.CobranzaAcuerdoPagoCuota c
                      INNER JOIN dbo.CobranzaAcuerdoPago a ON a.IdAcuerdo = c.IdAcuerdo
                      WHERE a.IdDocumentoCartera = @IdDocumentoCartera
                        AND a.Activo = 1
                        AND a.Estado IN ('ACTIVO', 'INCUMPLIDO')
                        AND ISNULL(c.PagoRecibido, 0) < c.MontoCuota
                  ), Aplicacion AS
                  (
                      SELECT IdCuota,
                             CASE
                                 WHEN @MontoPago <= AcumuladoAnterior THEN 0
                                 WHEN @MontoPago - AcumuladoAnterior >= SaldoCuota THEN SaldoCuota
                                 ELSE @MontoPago - AcumuladoAnterior
                             END AS MontoAplicado
                      FROM CuotasPendientes
                  )
                  UPDATE c
                  SET c.PagoRecibido = ISNULL(c.PagoRecibido, 0) + a.MontoAplicado,
                      c.Estado = CASE WHEN ISNULL(c.PagoRecibido, 0) + a.MontoAplicado >= c.MontoCuota THEN 'PAGADA' ELSE c.Estado END,
                      c.FechaPago = CASE WHEN ISNULL(c.PagoRecibido, 0) + a.MontoAplicado >= c.MontoCuota THEN GETDATE() ELSE c.FechaPago END
                  FROM dbo.CobranzaAcuerdoPagoCuota c
                  INNER JOIN Aplicacion a ON a.IdCuota = c.IdCuota
                  WHERE a.MontoAplicado > 0;

                  UPDATE acuerdo
                  SET Estado = CASE
                      WHEN NOT EXISTS (SELECT 1 FROM dbo.CobranzaAcuerdoPagoCuota c WHERE c.IdAcuerdo = acuerdo.IdAcuerdo AND c.Estado <> 'PAGADA') THEN 'CUMPLIDO'
                      WHEN EXISTS (SELECT 1 FROM dbo.CobranzaAcuerdoPagoCuota c WHERE c.IdAcuerdo = acuerdo.IdAcuerdo AND c.Estado = 'INCUMPLIDA') THEN 'INCUMPLIDO'
                      ELSE 'ACTIVO' END
                  FROM dbo.CobranzaAcuerdoPago acuerdo
                  WHERE acuerdo.IdDocumentoCartera = @IdDocumentoCartera AND acuerdo.Activo = 1;",
                CrearParametros(
                    new SqlParameter("@IdDocumentoCartera", idDocumentoCartera),
                    new SqlParameter("@MontoPago", montoPago)));
        }

        private void RecalcularCuotasDocumento(int idDocumentoCartera)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    EjecutarNonQuery(connection, transaction,
                        @"UPDATE cuota
                          SET cuota.PagoRecibido = 0, cuota.FechaPago = NULL,
                              cuota.Estado = CASE WHEN cuota.FechaVencimiento < CAST(GETDATE() AS DATE) THEN 'INCUMPLIDA' ELSE 'PENDIENTE' END
                          FROM dbo.CobranzaAcuerdoPagoCuota cuota
                          INNER JOIN dbo.CobranzaAcuerdoPago acuerdo ON acuerdo.IdAcuerdo = cuota.IdAcuerdo
                          WHERE acuerdo.IdDocumentoCartera = @IdDocumentoCartera AND acuerdo.Activo = 1",
                        CrearParametros(new SqlParameter("@IdDocumentoCartera", idDocumentoCartera)));

                    object total = EjecutarEscalar(connection, transaction,
                        @"SELECT ISNULL(SUM(MontoPagado), 0)
                          FROM dbo.CobranzaPago
                          WHERE IdDocumentoCartera = @IdDocumentoCartera
                            AND ISNULL(Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')",
                        CrearParametros(new SqlParameter("@IdDocumentoCartera", idDocumentoCartera)));
                    decimal monto = total == null || total == DBNull.Value ? 0m : Convert.ToDecimal(total);
                    if (monto > 0)
                        AplicarPagoACuotas(connection, transaction, idDocumentoCartera, monto);
                    transaction.Commit();
                }
            }
        }

        private void RegistrarBitacora(string entidad, int idEntidad, string accion, string valorAnterior, string valorNuevo, int usuarioId, string observacion, string detalleCliente360 = "", bool omitirActividadCliente360 = false)
        {
            if (!EsquemaCobranzaDisponible())
                return;

            EjecutarNonQuery(
                @"INSERT INTO dbo.CobranzaBitacora
                    (EntidadAfectada, IdEntidad, Accion, ValorAnterior, ValorNuevo, UsuarioId, Fecha, Observacion)
                  VALUES
                    (@EntidadAfectada, @IdEntidad, @Accion, @ValorAnterior, @ValorNuevo, @UsuarioId, GETDATE(), @Observacion)",
                CrearParametros(
                    new SqlParameter("@EntidadAfectada", NullIfEmpty(entidad)),
                    new SqlParameter("@IdEntidad", ValorNullable(idEntidad)),
                    new SqlParameter("@Accion", NullIfEmpty(accion)),
                    new SqlParameter("@ValorAnterior", ValorNullable(valorAnterior)),
                    new SqlParameter("@ValorNuevo", ValorNullable(valorNuevo)),
                    new SqlParameter("@UsuarioId", ValorNullable(usuarioId)),
                    new SqlParameter("@Observacion", ValorNullable(observacion))));
            if (omitirActividadCliente360)
                return;
            try
            {
                using (var conexion = new SqlConnection(_connectionString))
                {
                    conexion.Open();
                    global::AspxMvc.Cliente360ActividadService.RegistrarCobranza(conexion, null, entidad, idEntidad, usuarioId, accion,
                        "Anterior: " + valorAnterior + ". Nuevo: " + valorNuevo + ". " + detalleCliente360 + " " + observacion);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo registrar la actividad de cobranza ({0}).", ex.GetType().Name);
            }
        }

        private void RegistrarInteraccionGestionCliente360(int idGestion, CobranzaGestionInput input)
        {
            if (idGestion <= 0 || input == null || input.IdCliente <= 0)
                return;

            string tipo = (input.TipoGestion ?? string.Empty).Trim().ToUpperInvariant();
            string canal = "OTRO";
            string canalOtro = tipo;
            string titulo = "Gestión Cobranza: " + tipo;

            switch (tipo)
            {
                case "WHATSAPP":
                    canal = "WHATSAPP";
                    canalOtro = null;
                    titulo = "Gestión Cobranza: Mensaje WhatsApp";
                    break;
                case "LLAMADA":
                    canal = "LLAMADA";
                    canalOtro = null;
                    titulo = "Gestión Cobranza: Llamada";
                    break;
                case "CORREO":
                    canal = "CORREO";
                    canalOtro = null;
                    titulo = "Gestión Cobranza: Correo electrónico";
                    break;
                case "NOTA_INTERNA":
                    canal = "OTRO";
                    canalOtro = "Nota interna";
                    titulo = "Gestión Cobranza: Nota interna";
                    break;
                case "RECORDATORIO":
                    canal = "OTRO";
                    canalOtro = "Recordatorio";
                    titulo = "Gestión Cobranza: Recordatorio";
                    break;
                case "ACUERDO":
                    canal = "OTRO";
                    canalOtro = "Acuerdo de pago";
                    titulo = "Gestión Cobranza: Acuerdo de pago";
                    break;
                case "ESTADO_CUENTA":
                    canal = "OTRO";
                    canalOtro = "Estado de cuenta";
                    titulo = "Gestión Cobranza: Estado de cuenta";
                    break;
                case "SUSPENSION":
                    canal = "OTRO";
                    canalOtro = "Suspensión de servicio";
                    titulo = "Gestión Cobranza: Suspensión de servicio";
                    break;
            }

            string resultado = (input.Resultado ?? string.Empty).Trim();
            string obs = (input.Observacion ?? string.Empty).Trim();
            string resumen = string.IsNullOrWhiteSpace(obs)
                ? ("Gestión #" + idGestion + " (" + titulo + ") - Resultado: " + resultado)
                : (obs + " [Resultado: " + resultado + "]");

            string acuerdos = null;
            if (input.FechaPromesa.HasValue && input.MontoPrometido > 0)
                acuerdos = "Promesa de pago: " + input.FechaPromesa.Value.ToString("dd/MM/yyyy") + " (" + FormatearMonedaEcuador(input.MontoPrometido) + ")";
            else if (input.FechaRecordatorio.HasValue && !string.IsNullOrWhiteSpace(input.AsuntoRecordatorio))
                acuerdos = "Recordatorio: " + input.FechaRecordatorio.Value.ToString("dd/MM/yyyy HH:mm") + " - " + input.AsuntoRecordatorio.Trim();
            else if (input.ProximaFechaGestion.HasValue)
                acuerdos = "Próxima acción: " + input.ProximaFechaGestion.Value.ToString("dd/MM/yyyy HH:mm");

            string estado = acuerdos != null ? "EN_SEGUIMIENTO" : "RESUELTO";
            try
            {
                using (var conexion = new SqlConnection(_connectionString))
                {
                    conexion.Open();
                    int? ventaId = ObtenerVentaIdDocumento(conexion, input.IdDocumentoCartera, input.IdCliente);
                    global::AspxMvc.Cliente360ActividadService.RegistrarInteraccionCobranza(
                        conexion,
                        input.IdCliente,
                        input.UsuarioGestion,
                        ventaId,
                        canal,
                        canalOtro,
                        titulo,
                        resumen,
                        acuerdos,
                        estado,
                        CrearOperacionGuidCliente360("CobranzaGestion", idGestion));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo registrar la interacción de gestión ({0}).", ex.GetType().Name);
            }
        }

        private void RegistrarInteraccionRecordatorioCliente360(int idRecordatorio, CobranzaRecordatorioInput input)
        {
            if (idRecordatorio <= 0 || input == null || input.IdCliente <= 0)
                return;

            string asunto = (input.Asunto ?? "Seguimiento de cobranza").Trim();
            string desc = (input.Descripcion ?? string.Empty).Trim();
            string resumen = string.IsNullOrWhiteSpace(desc) ? asunto : (asunto + " — " + desc);
            string acuerdos = "Recordatorio programado para " + input.FechaRecordatorio.ToString("dd/MM/yyyy HH:mm") + " (hora Ecuador)";

            try
            {
                using (var conexion = new SqlConnection(_connectionString))
                {
                    conexion.Open();
                    int? ventaId = ObtenerVentaIdDocumento(conexion, input.IdDocumentoCartera, input.IdCliente);
                    global::AspxMvc.Cliente360ActividadService.RegistrarInteraccionCobranza(
                        conexion,
                        input.IdCliente,
                        input.UsuarioRegistro,
                        ventaId,
                        "OTRO",
                        "Recordatorio",
                        "Gestión Cobranza: Recordatorio",
                        resumen,
                        acuerdos,
                        "EN_SEGUIMIENTO",
                        CrearOperacionGuidCliente360("CobranzaRecordatorio", idRecordatorio));
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("Cliente 360: no se pudo registrar el recordatorio ({0}).", ex.GetType().Name);
            }
        }

        private static int? ObtenerVentaIdDocumento(SqlConnection conexion, int idDocumentoCartera, int idCliente)
        {
            if (conexion == null || idDocumentoCartera <= 0 || idCliente <= 0)
                return null;
            using (var cmd = new SqlCommand("SELECT TOP(1) IdOrigen FROM dbo.CobranzaDocumento WHERE IdDocumentoCartera=@doc AND IdCliente=@cli AND OrigenDocumento='GTCLIENTESSERVICIOS'", conexion))
            {
                cmd.Parameters.Add("@doc", SqlDbType.Int).Value = idDocumentoCartera;
                cmd.Parameters.Add("@cli", SqlDbType.Int).Value = idCliente;
                object res = cmd.ExecuteScalar();
                if (res != null && res != DBNull.Value)
                {
                    int ventaId = Convert.ToInt32(res, CultureInfo.InvariantCulture);
                    if (ventaId > 0) return ventaId;
                }
            }
            return null;
        }

        private static Guid CrearOperacionGuidCliente360(string entidad, int idEntidad)
        {
            using (var md5 = System.Security.Cryptography.MD5.Create())
            {
                byte[] hash = md5.ComputeHash(Encoding.UTF8.GetBytes("AspxMvc.Cobranza." + entidad + ":" + idEntidad.ToString(CultureInfo.InvariantCulture)));
                return new Guid(hash);
            }
        }

        private static void RegistrarBitacora(SqlConnection connection, SqlTransaction transaction, string entidad, int idEntidad, string accion, string valorAnterior, string valorNuevo, int usuarioId, string observacion, string detalleCliente360 = "")
        {
            EjecutarNonQuery(connection, transaction,
                @"INSERT INTO dbo.CobranzaBitacora
                    (EntidadAfectada, IdEntidad, Accion, ValorAnterior, ValorNuevo, UsuarioId, Fecha, Observacion)
                  VALUES
                    (@EntidadAfectada, @IdEntidad, @Accion, @ValorAnterior, @ValorNuevo, @UsuarioId, GETDATE(), @Observacion)",
                CrearParametros(
                    new SqlParameter("@EntidadAfectada", NullIfEmpty(entidad)),
                    new SqlParameter("@IdEntidad", ValorNullable(idEntidad)),
                    new SqlParameter("@Accion", NullIfEmpty(accion)),
                    new SqlParameter("@ValorAnterior", ValorNullable(valorAnterior)),
                    new SqlParameter("@ValorNuevo", ValorNullable(valorNuevo)),
                    new SqlParameter("@UsuarioId", ValorNullable(usuarioId)),
                    new SqlParameter("@Observacion", ValorNullable(observacion))));
            global::AspxMvc.Cliente360ActividadService.RegistrarCobranza(connection, transaction, entidad, idEntidad, usuarioId, accion,
                "Anterior: " + valorAnterior + ". Nuevo: " + valorNuevo + ". " + detalleCliente360 + " " + observacion);
        }

        private bool ExisteObjeto(string nombreCompleto, string tipo)
        {
            string cacheKey = "CobranzaDataAccess.Objeto." + nombreCompleto + "." + tipo;
            object cacheado = HttpRuntime.Cache[cacheKey];
            if (cacheado is bool)
                return (bool)cacheado;

            try
            {
                object valor = EjecutarEscalar(
                    "SELECT 1 FROM sys.objects WHERE object_id = OBJECT_ID(@Nombre) AND type = @Tipo",
                    CrearParametros(
                        new SqlParameter("@Nombre", nombreCompleto),
                        new SqlParameter("@Tipo", tipo)));
                bool existe = valor != null;
                HttpRuntime.Cache.Insert(cacheKey, existe, null, DateTime.UtcNow.AddMinutes(2), System.Web.Caching.Cache.NoSlidingExpiration);
                return existe;
            }
            catch
            {
                return false;
            }
        }

        private DataTable EjecutarTabla(string sql, IEnumerable<SqlParameter> parameters)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            using (SqlCommand command = new SqlCommand(sql, connection))
            using (SqlDataAdapter adapter = new SqlDataAdapter(command))
            {
                AgregarParametros(command, parameters);
                DataTable table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        private int EjecutarNonQuery(string sql, IEnumerable<SqlParameter> parameters)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                AgregarParametros(command, parameters);
                connection.Open();
                return command.ExecuteNonQuery();
            }
        }

        private int EjecutarEscalarEntero(string sql, IEnumerable<SqlParameter> parameters)
        {
            object valor = EjecutarEscalar(sql, parameters);
            if (valor == null || valor == DBNull.Value)
                return 0;

            int resultado;
            int.TryParse(Convert.ToString(valor), out resultado);
            return resultado;
        }

        private object EjecutarEscalar(string sql, IEnumerable<SqlParameter> parameters)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            using (SqlCommand command = new SqlCommand(sql, connection))
            {
                AgregarParametros(command, parameters);
                connection.Open();
                return command.ExecuteScalar();
            }
        }

        private static int EjecutarNonQuery(SqlConnection connection, SqlTransaction transaction, string sql, IEnumerable<SqlParameter> parameters)
        {
            using (SqlCommand command = new SqlCommand(sql, connection, transaction))
            {
                AgregarParametros(command, parameters);
                return command.ExecuteNonQuery();
            }
        }

        private static int EjecutarEscalarEntero(SqlConnection connection, SqlTransaction transaction, string sql, IEnumerable<SqlParameter> parameters)
        {
            object valor = EjecutarEscalar(connection, transaction, sql, parameters);
            if (valor == null || valor == DBNull.Value)
                return 0;

            int resultado;
            int.TryParse(Convert.ToString(valor), out resultado);
            return resultado;
        }

        private static object EjecutarEscalar(SqlConnection connection, SqlTransaction transaction, string sql, IEnumerable<SqlParameter> parameters)
        {
            using (SqlCommand command = new SqlCommand(sql, connection, transaction))
            {
                AgregarParametros(command, parameters);
                return command.ExecuteScalar();
            }
        }

        private static void AgregarParametros(SqlCommand command, IEnumerable<SqlParameter> parameters)
        {
            if (parameters == null)
                return;

            foreach (SqlParameter parameter in parameters)
                command.Parameters.Add(parameter);
        }

        private static List<SqlParameter> CrearParametros(params SqlParameter[] parameters)
        {
            return new List<SqlParameter>(parameters);
        }

        private static object ValorNullable(object valor)
        {
            if (valor == null)
                return DBNull.Value;

            if (valor is string && string.IsNullOrWhiteSpace(Convert.ToString(valor)))
                return DBNull.Value;

            if (valor is int && Convert.ToInt32(valor) <= 0)
                return DBNull.Value;

            return valor;
        }

        private static string NullIfEmpty(string valor)
        {
            return string.IsNullOrWhiteSpace(valor) ? string.Empty : valor.Trim();
        }

        private static string NullIfEmpty(string valor, string valorDefault)
        {
            return string.IsNullOrWhiteSpace(valor) ? valorDefault : valor.Trim();
        }

        private static DataTable CrearTablaHistorialVacia()
        {
            DataTable table = new DataTable();
            table.Columns.Add("IdGestion", typeof(int));
            table.Columns.Add("TipoGestion");
            table.Columns.Add("Resultado");
            table.Columns.Add("Observacion");
            table.Columns.Add("ProximaFechaGestion", typeof(DateTime));
            table.Columns.Add("FechaGestion", typeof(DateTime));
            table.Columns.Add("UsuarioGestionNombre");
            return table;
        }

        private static DataTable CrearEstadosMorosidadPredeterminados()
        {
            DataTable table = new DataTable();
            table.Columns.Add("Codigo");
            table.Columns.Add("Descripcion");
            table.Columns.Add("DiasMoraDesde", typeof(int));
            table.Columns.Add("DiasMoraHasta", typeof(int));
            table.Columns.Add("AccionSugerida");
            table.Columns.Add("EscalamientoSugerido");
            table.Columns.Add("OrdenVisual", typeof(int));

            AgregarEstadoMorosidadPredeterminado(table, "VIGENTE", "Vigente", 0, 0, "Enviar estado de cuenta", "COBRANZA", 1);
            AgregarEstadoMorosidadPredeterminado(table, "MORA_LEVE", "Mora leve", 1, 30, "Nueva llamada", "COBRANZA", 2);
            AgregarEstadoMorosidadPredeterminado(table, "MORA_MEDIA", "Mora media", 31, 60, "Enviar recordatorio", "COBRANZA", 3);
            AgregarEstadoMorosidadPredeterminado(table, "MORA_ALTA", "Mora alta", 61, 90, "Generar acuerdo de pago", "COBRANZA", 4);
            AgregarEstadoMorosidadPredeterminado(table, "MORA_CRITICA", "Mora critica", 91, null, "Bloquear / suspender servicio", "SUPERVISOR", 5);
            AgregarEstadoMorosidadPredeterminado(table, "EN_DISPUTA", "En disputa", null, null, "Escalar a supervisor", "SUPERVISOR", 6);
            AgregarEstadoMorosidadPredeterminado(table, "SUSPENDIDO", "Suspendido", null, null, "Enviar estado de cuenta", "COBRANZA", 7);
            AgregarEstadoMorosidadPredeterminado(table, "INCOBRABLE", "Incobrable", null, null, "Escalar a supervisor", "SUPERVISOR", 8);
            return table;
        }

        private static void AgregarEstadoMorosidadPredeterminado(DataTable table, string codigo, string descripcion, int? desde, int? hasta, string accion, string escalamiento, int orden)
        {
            DataRow row = table.NewRow();
            row["Codigo"] = codigo;
            row["Descripcion"] = descripcion;
            row["DiasMoraDesde"] = desde.HasValue ? (object)desde.Value : DBNull.Value;
            row["DiasMoraHasta"] = hasta.HasValue ? (object)hasta.Value : DBNull.Value;
            row["AccionSugerida"] = accion;
            row["EscalamientoSugerido"] = escalamiento;
            row["OrdenVisual"] = orden;
            table.Rows.Add(row);
        }

        private void EnriquecerCarteraConMorosidad(DataTable table)
        {
            if (table == null)
                return;

            AgregarColumnaSiNoExiste(table, "EstadoMorosidad");
            AgregarColumnaSiNoExiste(table, "AccionSugerida");
            AgregarColumnaSiNoExiste(table, "EscalamientoSugerido");
            DataTable estados = ObtenerEstadosMorosidad();

            foreach (DataRow row in table.Rows)
            {
                DataRow configuracion = ResolverConfiguracionMorosidad(row, estados);
                string estadoMorosidad = configuracion == null
                    ? ResolverEstadoMorosidadPredeterminado(row)
                    : Convert.ToString(configuracion["Descripcion"]);
                row["EstadoMorosidad"] = estadoMorosidad;
                row["AccionSugerida"] = configuracion == null
                    ? ResolverAccionSugeridaPredeterminada(estadoMorosidad)
                    : Convert.ToString(configuracion["AccionSugerida"]);
                row["EscalamientoSugerido"] = configuracion == null
                    ? ResolverEscalamientoSugeridoPredeterminado(estadoMorosidad)
                    : Convert.ToString(configuracion["EscalamientoSugerido"]);
            }
        }

        private static void AgregarColumnaSiNoExiste(DataTable table, string columnName)
        {
            if (!table.Columns.Contains(columnName))
                table.Columns.Add(columnName);
        }

        private static DataRow ResolverConfiguracionMorosidad(DataRow row, DataTable estados)
        {
            if (estados == null || estados.Rows.Count == 0)
                return null;

            string estadoCobranza = row.Table.Columns.Contains("EstadoCobranza")
                ? Convert.ToString(row["EstadoCobranza"]).Trim().ToUpperInvariant()
                : string.Empty;
            int diasMora = row.Table.Columns.Contains("DiasMora") && row["DiasMora"] != DBNull.Value
                ? Convert.ToInt32(row["DiasMora"])
                : 0;
            string codigo = estadoCobranza == "DISPUTA" ? "EN_DISPUTA"
                : estadoCobranza == "SUSPENDIDO" ? "SUSPENDIDO"
                : estadoCobranza == "CANCELADO" ? "INCOBRABLE"
                : (estadoCobranza == "PROMESA_INCUMPLIDA" || estadoCobranza == "ACUERDO_INCUMPLIDO") ? "MORA_CRITICA"
                : string.Empty;

            foreach (DataRow estado in estados.Rows)
            {
                if (!string.IsNullOrEmpty(codigo) && string.Equals(Convert.ToString(estado["Codigo"]), codigo, StringComparison.OrdinalIgnoreCase))
                    return estado;

                if (string.IsNullOrEmpty(codigo) && estado["DiasMoraDesde"] != DBNull.Value)
                {
                    int desde = Convert.ToInt32(estado["DiasMoraDesde"]);
                    int hasta = estado["DiasMoraHasta"] == DBNull.Value ? int.MaxValue : Convert.ToInt32(estado["DiasMoraHasta"]);
                    if (diasMora >= desde && diasMora <= hasta)
                        return estado;
                }
            }

            return null;
        }

        private static string ResolverEstadoMorosidadPredeterminado(DataRow row)
        {
            string estadoCobranza = row.Table.Columns.Contains("EstadoCobranza")
                ? Convert.ToString(row["EstadoCobranza"]).Trim().ToUpperInvariant()
                : string.Empty;

            int diasMora = 0;
            if (row.Table.Columns.Contains("DiasMora") && row["DiasMora"] != DBNull.Value)
                diasMora = Convert.ToInt32(row["DiasMora"]);

            if (estadoCobranza == "DISPUTA")
                return "EN DISPUTA";
            if (estadoCobranza == "SUSPENDIDO")
                return "SUSPENDIDO";
            if (estadoCobranza == "CANCELADO")
                return "INCOBRABLE";
            if (estadoCobranza == "PROMESA_INCUMPLIDA" || estadoCobranza == "ACUERDO_INCUMPLIDO")
                return "MORA CRITICA";
            if (diasMora <= 0)
                return "VIGENTE";
            if (diasMora <= 30)
                return "MORA LEVE";
            if (diasMora <= 60)
                return "MORA MEDIA";
            if (diasMora <= 90)
                return "MORA ALTA";
            return "MORA CRITICA";
        }

        private static string ResolverAccionSugeridaPredeterminada(string estadoMorosidad)
        {
            switch ((estadoMorosidad ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "EN DISPUTA":
                    return "Escalar a supervisor";
                case "SUSPENDIDO":
                    return "Enviar estado de cuenta";
                case "INCOBRABLE":
                    return "Escalar a supervisor";
                case "MORA CRITICA":
                    return "Bloquear / suspender servicio";
                case "MORA ALTA":
                    return "Generar acuerdo de pago";
                case "MORA MEDIA":
                    return "Enviar recordatorio";
                case "MORA LEVE":
                    return "Nueva llamada";
                default:
                    return "Enviar estado de cuenta";
            }
        }

        private static string ResolverEscalamientoSugeridoPredeterminado(string estadoMorosidad)
        {
            switch ((estadoMorosidad ?? string.Empty).Trim().ToUpperInvariant())
            {
                case "EN DISPUTA":
                case "INCOBRABLE":
                case "MORA CRITICA":
                    return "SUPERVISOR";
                default:
                    return "COBRANZA";
            }
        }

        private static DataTable FiltrarPorEstadoMorosidad(DataTable source, string estadoMorosidad)
        {
            if (source == null)
                return new DataTable();

            if (string.IsNullOrWhiteSpace(estadoMorosidad) || !source.Columns.Contains("EstadoMorosidad"))
                return source;

            DataTable filtered = source.Clone();
            foreach (DataRow row in source.Rows)
            {
                if (!string.Equals(Convert.ToString(row["EstadoMorosidad"]), estadoMorosidad.Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;

                filtered.ImportRow(row);
            }

            return filtered;
        }

        private static DataTable CrearTablaPromesasVacia()
        {
            DataTable table = new DataTable();
            table.Columns.Add("IdPromesa", typeof(int));
            table.Columns.Add("IdDocumentoCartera", typeof(int));
            table.Columns.Add("IdCliente", typeof(int));
            table.Columns.Add("Cliente");
            table.Columns.Add("NumeroDocumento");
            table.Columns.Add("FechaPromesa", typeof(DateTime));
            table.Columns.Add("MontoPrometido", typeof(decimal));
            table.Columns.Add("Estado");
            table.Columns.Add("Observacion");
            table.Columns.Add("FechaCumplimiento", typeof(DateTime));
            table.Columns.Add("MotivoIncumplimiento");
            table.Columns.Add("UsuarioRegistroNombre");
            table.Columns.Add("FechaRegistro", typeof(DateTime));
            return table;
        }

        private static DataTable CrearTablaAcuerdosVacia()
        {
            DataTable table = new DataTable();
            table.Columns.Add("IdAcuerdo", typeof(int));
            table.Columns.Add("IdCliente", typeof(int));
            table.Columns.Add("IdDocumentoCartera", typeof(int));
            table.Columns.Add("Cliente");
            table.Columns.Add("NumeroDocumento");
            table.Columns.Add("MontoTotal", typeof(decimal));
            table.Columns.Add("MontoInicial", typeof(decimal));
            table.Columns.Add("NumeroCuotas", typeof(int));
            table.Columns.Add("FechaInicio", typeof(DateTime));
            table.Columns.Add("Estado");
            table.Columns.Add("Observacion");
            table.Columns.Add("FechaRegistro", typeof(DateTime));
            table.Columns.Add("UsuarioRegistroNombre");
            return table;
        }

        private static DataTable CrearTablaCuotasVacia()
        {
            DataTable table = new DataTable();
            table.Columns.Add("IdCuota", typeof(int));
            table.Columns.Add("IdAcuerdo", typeof(int));
            table.Columns.Add("NumeroCuota", typeof(int));
            table.Columns.Add("FechaVencimiento", typeof(DateTime));
            table.Columns.Add("MontoCuota", typeof(decimal));
            table.Columns.Add("PagoRecibido", typeof(decimal));
            table.Columns.Add("Estado");
            table.Columns.Add("FechaPago", typeof(DateTime));
            return table;
        }

        private static DataTable CrearTablaRecordatoriosVacia()
        {
            DataTable table = new DataTable();
            table.Columns.Add("IdRecordatorio", typeof(int));
            table.Columns.Add("IdCliente", typeof(int));
            table.Columns.Add("IdDocumentoCartera", typeof(int));
            table.Columns.Add("Cliente");
            table.Columns.Add("NumeroDocumento");
            table.Columns.Add("FechaRecordatorio", typeof(DateTime));
            table.Columns.Add("Asunto");
            table.Columns.Add("Descripcion");
            table.Columns.Add("Estado");
            table.Columns.Add("UsuarioAsignado", typeof(int));
            table.Columns.Add("Responsable");
            table.Columns.Add("FechaRegistro", typeof(DateTime));
            table.Columns.Add("EsAutomatico", typeof(bool));
            table.Columns.Add("CodigoRegla");
            table.Columns.Add("Prioridad");
            table.Columns.Add("EntidadOrigen");
            table.Columns.Add("IdEntidadOrigen", typeof(int));
            return table;
        }

        private static DataTable CrearTablaBitacoraVacia()
        {
            DataTable table = new DataTable();
            table.Columns.Add("IdBitacora", typeof(int));
            table.Columns.Add("EntidadAfectada");
            table.Columns.Add("IdEntidad", typeof(int));
            table.Columns.Add("Accion");
            table.Columns.Add("ValorAnterior");
            table.Columns.Add("ValorNuevo");
            table.Columns.Add("UsuarioId", typeof(int));
            table.Columns.Add("UsuarioNombre");
            table.Columns.Add("Fecha", typeof(DateTime));
            table.Columns.Add("Observacion");
            return table;
        }

        private static DataTable CrearTablaCierreDiaResumenVacia()
        {
            DataTable table = new DataTable();
            table.Columns.Add("Indicador");
            table.Columns.Add("Valor", typeof(decimal));
            table.Columns.Add("TipoValor");
            return table;
        }

        private static DataTable CrearTablaCierreDiaGestionesVacia()
        {
            DataTable table = new DataTable();
            table.Columns.Add("FechaGestion", typeof(DateTime));
            table.Columns.Add("Cliente");
            table.Columns.Add("NumeroDocumento");
            table.Columns.Add("TipoGestion");
            table.Columns.Add("Resultado");
            table.Columns.Add("UsuarioGestionNombre");
            table.Columns.Add("ProximaFechaGestion", typeof(DateTime));
            table.Columns.Add("Observacion");
            return table;
        }

        private static DataTable CrearTablaCierreDiaPendientesVacia()
        {
            DataTable table = new DataTable();
            table.Columns.Add("TipoPendiente");
            table.Columns.Add("Cliente");
            table.Columns.Add("NumeroDocumento");
            table.Columns.Add("FechaCompromiso", typeof(DateTime));
            table.Columns.Add("Responsable");
            table.Columns.Add("Estado");
            table.Columns.Add("Observacion");
            return table;
        }

        private static DataTable CrearTablaCierreDiaHistorialVacia()
        {
            DataTable table = new DataTable();
            table.Columns.Add("IdCierreDia", typeof(int));
            table.Columns.Add("FechaCierre", typeof(DateTime));
            table.Columns.Add("Responsable");
            table.Columns.Add("UsuarioCierreNombre");
            table.Columns.Add("TotalPagos", typeof(int));
            table.Columns.Add("MontoRecuperado", typeof(decimal));
            table.Columns.Add("PromesasCreadas", typeof(int));
            table.Columns.Add("PromesasIncumplidas", typeof(int));
            table.Columns.Add("GestionesRealizadas", typeof(int));
            table.Columns.Add("ClientesContactados", typeof(int));
            table.Columns.Add("PendientesManana", typeof(int));
            table.Columns.Add("Observacion");
            table.Columns.Add("FechaRegistro", typeof(DateTime));
            return table;
        }

        private static DataTable CrearTablaPagosVacia()
        {
            DataTable table = new DataTable();
            table.Columns.Add("IdPago", typeof(int));
            table.Columns.Add("IdDocumentoCartera", typeof(int));
            table.Columns.Add("IdCliente", typeof(int));
            table.Columns.Add("Cliente");
            table.Columns.Add("NumeroDocumento");
            table.Columns.Add("FechaPago", typeof(DateTime));
            table.Columns.Add("MontoPagado", typeof(decimal));
            table.Columns.Add("MetodoPago");
            table.Columns.Add("Referencia");
            table.Columns.Add("Observacion");
            table.Columns.Add("Estado");
            table.Columns.Add("FechaRegistro", typeof(DateTime));
            table.Columns.Add("UsuarioRegistroNombre");
            table.Columns.Add("RutaArchivo");
            return table;
        }

        private static DataTable CrearTablaResumenKpiVacia()
        {
            DataTable table = new DataTable();
            table.Columns.Add("Indicador");
            table.Columns.Add("Valor", typeof(decimal));
            return table;
        }

        private static DataTable FiltrarCarteraFallback(DataTable source, CobranzaFiltro filtro)
        {
            if (source == null)
                return new DataTable();

            if (filtro == null)
                return source;

            DataTable filtered = source.Clone();
            foreach (DataRow row in source.Rows)
            {
                if (filtro.IdCliente > 0 && Convert.ToInt32(row["IdCliente"]) != filtro.IdCliente)
                    continue;

                if (!string.IsNullOrWhiteSpace(filtro.BusquedaGeneral))
                {
                    string q = filtro.BusquedaGeneral.Trim();
                    bool coincide = Convert.ToString(row["Cliente"]).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                        || Convert.ToString(row["Identificacion"]).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0
                        || string.Equals(Convert.ToString(row["IdCliente"]), q, StringComparison.OrdinalIgnoreCase)
                        || Convert.ToString(row["NumeroDocumento"]).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                    if (!coincide)
                        continue;
                }

                if (!string.IsNullOrWhiteSpace(filtro.Cliente) &&
                    Convert.ToString(row["Cliente"]).IndexOf(filtro.Cliente.Trim(), StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                if (!string.IsNullOrWhiteSpace(filtro.Identificacion) &&
                    Convert.ToString(row["Identificacion"]).IndexOf(filtro.Identificacion.Trim(), StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                if (!string.IsNullOrWhiteSpace(filtro.EstadoCobranza) &&
                    !string.Equals(Convert.ToString(row["EstadoCobranza"]), filtro.EstadoCobranza.Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!string.IsNullOrWhiteSpace(filtro.RangoAntiguedad) &&
                    !string.Equals(Convert.ToString(row["RangoAntiguedad"]), filtro.RangoAntiguedad.Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!string.IsNullOrWhiteSpace(filtro.EstadoMorosidad) &&
                    (!row.Table.Columns.Contains("EstadoMorosidad") ||
                     !string.Equals(Convert.ToString(row["EstadoMorosidad"]), filtro.EstadoMorosidad.Trim(), StringComparison.OrdinalIgnoreCase)))
                    continue;

                if (!string.IsNullOrWhiteSpace(filtro.TipoCliente) &&
                    !string.Equals(Convert.ToString(row["TipoCliente"]), filtro.TipoCliente.Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;

                DateTime fechaVencimiento = DateTime.MinValue;
                if ((filtro.FechaDesde.HasValue || filtro.FechaHasta.HasValue)
                    && !DateTime.TryParse(Convert.ToString(row["FechaVencimiento"]), out fechaVencimiento))
                    continue;
                if (filtro.FechaDesde.HasValue && fechaVencimiento.Date < filtro.FechaDesde.Value.Date)
                    continue;
                if (filtro.FechaHasta.HasValue && fechaVencimiento.Date > filtro.FechaHasta.Value.Date)
                    continue;

                int responsableCobranzaId = row["ResponsableCobranzaId"] == DBNull.Value ? 0 : Convert.ToInt32(row["ResponsableCobranzaId"]);
                if (filtro.ResponsableCobranzaId > 0 && responsableCobranzaId != filtro.ResponsableCobranzaId)
                    continue;

                filtered.ImportRow(row);
            }

            return filtered;
        }

        internal static DateTime ObtenerFechaHoraEcuador()
        {
            try
            {
                TimeZoneInfo tz = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
                return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, tz);
            }
            catch
            {
                return DateTime.UtcNow.AddHours(-5);
            }
        }

        internal static string FormatearMonedaEcuador(decimal monto)
        {
            CultureInfo culturaEcuador = CultureInfo.GetCultureInfo("es-EC");
            return "$ " + monto.ToString("N2", culturaEcuador);
        }

        internal static string ObtenerDatosBancariosOficiales()
        {
            return "• Empresa: NÚMEROS ASESORÍA LEGAL Y TRIBUTARIA S.A.S.\n"
                 + "• RUC: 1793225825001\n"
                 + "• Banco Pichincha – Cuenta Corriente N.º 2100332918\n"
                 + "• Correo: administrativo@numerosasesores.com\n"
                 + "• WhatsApp: 098-458-2615";
        }

        internal static IList<CobranzaPlantillaWhatsapp> ObtenerPlantillasWhatsapp()
        {
            return new List<CobranzaPlantillaWhatsapp>
            {
                new CobranzaPlantillaWhatsapp
                {
                    Codigo = "PAGO_PENDIENTE",
                    Nombre = "1. Recordatorio de pago pendiente",
                    Cuerpo = "Estimado/a {CLIENTE}, le saludamos de Cobranzas de Números Asesoría Legal y Tributaria.\n\n"
                           + "Le informamos que su cuenta (Cód. {CODIGO}) registra un saldo pendiente de {SALDO}, correspondiente a:\n"
                           + "{DETALLE_SERVICIOS}\n\n"
                           + "Para facilitar su pago, le compartimos nuestros datos bancarios oficiales:\n"
                           + "{DATOS_BANCARIOS}\n\n"
                           + "Agradecemos remitir su comprobante o confirmarnos cualquier consulta."
                },
                new CobranzaPlantillaWhatsapp
                {
                    Codigo = "DOCUMENTO_VENCIDO",
                    Nombre = "2. Recordatorio de documento vencido",
                    Cuerpo = "Estimado/a {CLIENTE}, le saludamos de Cobranzas de Números Asesoría Legal y Tributaria.\n\n"
                           + "Le recordamos que su cuenta (Cód. {CODIGO}) mantiene valores vencidos por {SALDO}:\n"
                           + "{DETALLE_SERVICIOS}\n\n"
                           + "Le solicitamos regularizar su pago a la brevedad para mantener activos sus servicios. Puede realizar la transferencia a:\n"
                           + "{DATOS_BANCARIOS}\n\n"
                           + "Por favor confírmenos su fecha de pago o envíenos el comprobante."
                },
                new CobranzaPlantillaWhatsapp
                {
                    Codigo = "SEGUIMIENTO_COMPROMISO",
                    Nombre = "3. Seguimiento de compromiso de pago",
                    Cuerpo = "Estimado/a {CLIENTE}, le saludamos cordialmente de Números Asesoría Legal y Tributaria.\n\n"
                           + "Damos seguimiento al compromiso de pago registrado en su cuenta (Cód. {CODIGO}) por un saldo total de {SALDO}:\n"
                           + "{DETALLE_SERVICIOS}\n\n"
                           + "Quedamos atentos a su comprobante de transferencia a:\n"
                           + "{DATOS_BANCARIOS}"
                },
                new CobranzaPlantillaWhatsapp
                {
                    Codigo = "ENVIO_ESTADO_CUENTA",
                    Nombre = "4. Envío de estado de cuenta",
                    Cuerpo = "Estimado/a {CLIENTE}, le compartimos el resumen actualizado de su estado de cuenta (Cód. {CODIGO}) con un saldo pendiente de {SALDO}:\n"
                           + "{DETALLE_SERVICIOS}\n\n"
                           + "Datos bancarios para su pago:\n"
                           + "{DATOS_BANCARIOS}\n\n"
                           + "Quedamos atentos a su confirmación."
                },
                new CobranzaPlantillaWhatsapp
                {
                    Codigo = "SEGUIMIENTO_GENERAL",
                    Nombre = "5. Mensaje de seguimiento general",
                    Cuerpo = "Buenos días, estimado/a {CLIENTE}. Le saluda el área de Cobranzas de Números Asesoría Legal y Tributaria.\n\n"
                           + "Nos comunicamos respecto a su cuenta (Cód. {CODIGO}) con saldo pendiente de {SALDO}:\n"
                           + "{DETALLE_SERVICIOS}\n\n"
                           + "Si ya realizó el pago o requiere coordinar una fecha, por favor escríbanos por este medio. Datos de pago:\n"
                           + "{DATOS_BANCARIOS}"
                }
            };
        }

        internal static string GenerarMensajeWhatsapp(string codigoPlantilla, int idCliente, string nombreCliente, decimal saldoTotal, DataTable documentos)
        {
            return GenerarMensajeWhatsapp(codigoPlantilla, idCliente, nombreCliente, saldoTotal, documentos, false, 0);
        }

        internal static string GenerarMensajeWhatsapp(string codigoPlantilla, int idCliente, string nombreCliente, decimal saldoTotal, DataTable documentos, bool esIndividual, int idDocumentoSeleccionado)
        {
            IList<CobranzaPlantillaWhatsapp> catalogo = ObtenerPlantillasWhatsapp();
            CobranzaPlantillaWhatsapp plantilla = catalogo.FirstOrDefault(p => string.Equals(p.Codigo, codigoPlantilla, StringComparison.OrdinalIgnoreCase))
                ?? catalogo[0];

            DataTable tablaAlcance = documentos != null ? documentos.Clone() : null;
            decimal saldoAlcance = 0m;
            string numeroDocIndividual = string.Empty;

            if (esIndividual)
            {
                if (documentos == null || idDocumentoSeleccionado <= 0)
                    return string.Empty;

                foreach (DataRow row in documentos.Rows)
                {
                    int idDoc = row.Table.Columns.Contains("IdDocumentoCartera") && row["IdDocumentoCartera"] != DBNull.Value
                        ? Convert.ToInt32(row["IdDocumentoCartera"], CultureInfo.InvariantCulture)
                        : 0;
                    if (idDoc != idDocumentoSeleccionado)
                        continue;

                    decimal saldoFila = row.Table.Columns.Contains("SaldoPendiente") && row["SaldoPendiente"] != DBNull.Value
                        ? Convert.ToDecimal(row["SaldoPendiente"], CultureInfo.InvariantCulture)
                        : 0m;
                    if (saldoFila <= 0m)
                        return string.Empty;

                    tablaAlcance.ImportRow(row);
                    saldoAlcance = saldoFila;
                    if (row.Table.Columns.Contains("NumeroDocumento") && row["NumeroDocumento"] != DBNull.Value)
                        numeroDocIndividual = Convert.ToString(row["NumeroDocumento"], CultureInfo.InvariantCulture).Trim();
                    break;
                }

                if (tablaAlcance == null || tablaAlcance.Rows.Count == 0)
                    return string.Empty;
            }
            else if (documentos != null && documentos.Rows.Count > 0)
            {
                foreach (DataRow row in documentos.Rows)
                {
                    decimal saldoFila = row.Table.Columns.Contains("SaldoPendiente") && row["SaldoPendiente"] != DBNull.Value
                        ? Convert.ToDecimal(row["SaldoPendiente"], CultureInfo.InvariantCulture)
                        : 0m;
                    if (saldoFila <= 0m)
                        continue;

                    tablaAlcance.ImportRow(row);
                    saldoAlcance += saldoFila;
                }
            }
            else
            {
                saldoAlcance = saldoTotal < 0m ? 0m : saldoTotal;
            }

            string clienteSeguro = string.IsNullOrWhiteSpace(nombreCliente) ? "Estimado cliente" : nombreCliente.Trim();
            string codigoSeguro = idCliente > 0 ? idCliente.ToString(CultureInfo.InvariantCulture) : "S/C";
            if (esIndividual && !string.IsNullOrWhiteSpace(numeroDocIndividual))
                codigoSeguro += " · Doc. " + numeroDocIndividual;

            string saldoSeguro = FormatearMonedaEcuador(saldoAlcance < 0m ? 0m : saldoAlcance);
            string detalleServicios = ConstruirDetalleServiciosWhatsapp(tablaAlcance);
            string datosBancarios = ObtenerDatosBancariosOficiales();

            string mensaje = (plantilla.Cuerpo ?? string.Empty)
                .Replace("{CLIENTE}", clienteSeguro)
                .Replace("{CODIGO}", codigoSeguro)
                .Replace("{SALDO}", saldoSeguro)
                .Replace("{DETALLE_SERVICIOS}", detalleServicios)
                .Replace("{DATOS_BANCARIOS}", datosBancarios);

            return System.Text.RegularExpressions.Regex.Replace(mensaje, @"\{[A-Z0-9_]+\}", string.Empty).Trim();
        }

        private static string ConstruirDetalleServiciosWhatsapp(DataTable documentos)
        {
            if (documentos == null || documentos.Rows.Count == 0)
                return "• Obligación pendiente de cobranza";

            StringBuilder sb = new StringBuilder();
            int agregados = 0;
            foreach (DataRow row in documentos.Rows)
            {
                decimal saldo = row.Table.Columns.Contains("SaldoPendiente") && row["SaldoPendiente"] != DBNull.Value
                    ? Convert.ToDecimal(row["SaldoPendiente"])
                    : 0m;
                if (saldo <= 0m)
                    continue;

                string servicio = row.Table.Columns.Contains("Servicio") && row["Servicio"] != DBNull.Value
                    ? Convert.ToString(row["Servicio"]).Trim()
                    : string.Empty;
                string numero = row.Table.Columns.Contains("NumeroDocumento") && row["NumeroDocumento"] != DBNull.Value
                    ? Convert.ToString(row["NumeroDocumento"]).Trim()
                    : string.Empty;

                if (sb.Length > 0)
                    sb.Append("\n");

                string etiqueta = !string.IsNullOrWhiteSpace(servicio) && !string.IsNullOrWhiteSpace(numero)
                    ? servicio + " (" + numero + ")"
                    : (!string.IsNullOrWhiteSpace(servicio) ? servicio : (!string.IsNullOrWhiteSpace(numero) ? numero : "Servicio pendiente"));

                sb.Append("• ").Append(etiqueta).Append(": ").Append(FormatearMonedaEcuador(saldo));
                agregados++;
            }

            return agregados > 0 ? sb.ToString() : "• Obligación pendiente de cobranza";
        }

        internal int CancelarRecordatoriosPendientesCliente(int idCliente, int usuarioId, string motivo)
        {
            ValidarEsquema();
            if (idCliente <= 0)
                throw new InvalidOperationException("Seleccione un cliente valido.");

            DataTable pendientes = EjecutarTabla(
                @"SELECT IdRecordatorio
                  FROM dbo.CobranzaRecordatorio
                  WHERE IdCliente = @IdCliente
                    AND Activo = 1
                    AND Estado = 'PENDIENTE'",
                CrearParametros(new SqlParameter("@IdCliente", idCliente)));

            if (pendientes.Rows.Count == 0)
                return 0;

            string observacion = string.IsNullOrWhiteSpace(motivo) ? "Cancelado desde ficha rapida de cartera" : motivo.Trim();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        foreach (DataRow row in pendientes.Rows)
                        {
                            int idRecordatorio = Convert.ToInt32(row["IdRecordatorio"]);
                            EjecutarNonQuery(
                                connection,
                                transaction,
                                @"UPDATE dbo.CobranzaRecordatorio
                                  SET Estado = 'CANCELADO'
                                  WHERE IdRecordatorio = @IdRecordatorio
                                    AND Activo = 1
                                    AND Estado = 'PENDIENTE'",
                                CrearParametros(new SqlParameter("@IdRecordatorio", idRecordatorio)));

                            RegistrarBitacora(
                                connection,
                                transaction,
                                "CobranzaRecordatorio",
                                idRecordatorio,
                                "CAMBIO_ESTADO",
                                "PENDIENTE",
                                "CANCELADO",
                                usuarioId,
                                observacion);
                        }

                        transaction.Commit();
                        return pendientes.Rows.Count;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        public bool ActualizarDeudaYAbonoDocumento(int idDocumentoCartera, decimal nuevaDeuda, decimal nuevoAbono, int usuarioId, out string mensaje)
        {
            mensaje = string.Empty;
            nuevaDeuda = Math.Round(nuevaDeuda, 2, MidpointRounding.AwayFromZero);
            nuevoAbono = Math.Round(nuevoAbono, 2, MidpointRounding.AwayFromZero);

            if (idDocumentoCartera <= 0 || nuevaDeuda < 0m || nuevoAbono < 0m)
            {
                mensaje = "Los valores de deuda y abono deben ser mayores o iguales a cero.";
                return false;
            }

            if (!EsquemaCobranzaDisponible())
            {
                mensaje = "El esquema de cobranza no está disponible.";
                return false;
            }

            bool tienePagosSistema = ExisteObjeto("dbo.GTPAGOSERVICIOS", "U");
            bool tieneCondonacion = ExisteObjeto("dbo.GTLiquidacionDevolucionDetalleDeuda", "U")
                && ExisteObjeto("dbo.GTLiquidacionDevolucion", "U");

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted))
                {
                    try
                    {
                        int idCliente = 0;
                        string origenDocumento = string.Empty;
                        int idOrigen = 0;
                        string estadoActual = string.Empty;

                        using (SqlCommand cmdDoc = new SqlCommand(
                            @"SELECT IdCliente, ISNULL(OrigenDocumento, '') AS OrigenDocumento, ISNULL(IdOrigen, 0) AS IdOrigen, ISNULL(EstadoCobranza, 'PENDIENTE') AS EstadoCobranza
                              FROM dbo.CobranzaDocumento
                              WHERE IdDocumentoCartera = @IdDoc", connection, transaction))
                        {
                            cmdDoc.Parameters.AddWithValue("@IdDoc", idDocumentoCartera);
                            using (SqlDataReader reader = cmdDoc.ExecuteReader())
                            {
                                if (!reader.Read())
                                {
                                    transaction.Rollback();
                                    mensaje = "No se encontró el documento seleccionado.";
                                    return false;
                                }
                                idCliente = Convert.ToInt32(reader["IdCliente"]);
                                origenDocumento = Convert.ToString(reader["OrigenDocumento"]).Trim().ToUpperInvariant();
                                idOrigen = Convert.ToInt32(reader["IdOrigen"]);
                                estadoActual = Convert.ToString(reader["EstadoCobranza"]).Trim().ToUpperInvariant();
                            }
                        }

                        decimal anticipo = 0m;
                        decimal montoPagadoSistema = 0m;
                        if (origenDocumento == "GTCLIENTESSERVICIOS" && idOrigen > 0)
                        {
                            using (SqlCommand cmdUpdVenta = new SqlCommand(
                                @"UPDATE dbo.GTCLIENTESSERVICIOS SET total = @NuevaDeuda WHERE sec = @IdOrigen",
                                connection, transaction))
                            {
                                cmdUpdVenta.Parameters.AddWithValue("@NuevaDeuda", nuevaDeuda);
                                cmdUpdVenta.Parameters.AddWithValue("@IdOrigen", idOrigen);
                                cmdUpdVenta.ExecuteNonQuery();
                            }

                            using (SqlCommand cmdAnt = new SqlCommand(
                                @"IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'anticipo') IS NOT NULL
                                      SELECT CAST(ISNULL(anticipo, 0) AS DECIMAL(18,2)) FROM dbo.GTCLIENTESSERVICIOS WHERE sec = @IdOrigen
                                  ELSE
                                      SELECT CAST(0 AS DECIMAL(18,2))",
                                connection, transaction))
                            {
                                cmdAnt.Parameters.AddWithValue("@IdOrigen", idOrigen);
                                object valAnt = cmdAnt.ExecuteScalar();
                                if (valAnt != null && valAnt != DBNull.Value)
                                    anticipo = Convert.ToDecimal(valAnt);
                            }

                            if (tienePagosSistema)
                            {
                                using (SqlCommand cmdSys = new SqlCommand(
                                    @"SELECT CAST(ISNULL(SUM(ISNULL(pago, 0)), 0) AS DECIMAL(18,2))
                                      FROM dbo.GTPAGOSERVICIOS
                                      WHERE idServicio = @IdOrigen AND ISNULL(estado, '') <> 'ELIMINADO'",
                                    connection, transaction))
                                {
                                    cmdSys.Parameters.AddWithValue("@IdOrigen", idOrigen);
                                    object valSys = cmdSys.ExecuteScalar();
                                    if (valSys != null && valSys != DBNull.Value)
                                        montoPagadoSistema = Convert.ToDecimal(valSys);
                                }
                            }
                        }

                        decimal montoPagadoCobranza = 0m;
                        using (SqlCommand cmdCob = new SqlCommand(
                            @"SELECT CAST(ISNULL(SUM(ISNULL(MontoPagado, 0)), 0) AS DECIMAL(18,2))
                              FROM dbo.CobranzaPago
                              WHERE IdDocumentoCartera = @IdDoc AND ISNULL(Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')",
                            connection, transaction))
                        {
                            cmdCob.Parameters.AddWithValue("@IdDoc", idDocumentoCartera);
                            object valCob = cmdCob.ExecuteScalar();
                            if (valCob != null && valCob != DBNull.Value)
                                montoPagadoCobranza = Convert.ToDecimal(valCob);
                        }

                        decimal montoCondonado = 0m;
                        if (tieneCondonacion)
                        {
                            using (SqlCommand cmdCond = new SqlCommand(
                                @"SELECT CAST(ISNULL(SUM(ISNULL(detalle.MontoCondonado, 0)), 0) AS DECIMAL(18,2))
                                  FROM dbo.GTLiquidacionDevolucionDetalleDeuda detalle
                                  INNER JOIN dbo.GTLiquidacionDevolucion liquidacion ON liquidacion.Id = detalle.LiquidacionId
                                  WHERE detalle.IdDocumentoCartera = @IdDoc AND liquidacion.Estado = 'PAGADA'",
                                connection, transaction))
                            {
                                cmdCond.Parameters.AddWithValue("@IdDoc", idDocumentoCartera);
                                object valCond = cmdCond.ExecuteScalar();
                                if (valCond != null && valCond != DBNull.Value)
                                    montoCondonado = Convert.ToDecimal(valCond);
                            }
                        }

                        decimal montoPagadoCobranzaObjetivo = nuevoAbono - montoPagadoSistema;
                        if (montoPagadoCobranzaObjetivo < 0m)
                        {
                            transaction.Rollback();
                            mensaje = "El abono no puede ser menor a los pagos registrados en el sistema ($" + montoPagadoSistema.ToString("N2") + ").";
                            return false;
                        }

                        decimal diferenciaCobranza = montoPagadoCobranzaObjetivo - montoPagadoCobranza;
                        if (diferenciaCobranza > 0m)
                        {
                            using (SqlCommand cmdInsPago = new SqlCommand(
                                @"INSERT INTO dbo.CobranzaPago
                                    (IdDocumentoCartera, IdCliente, FechaPago, MontoPagado, MetodoPago, Referencia, Observacion, Estado, UsuarioRegistro, FechaRegistro)
                                  VALUES
                                    (@IdDocumentoCartera, @IdCliente, GETDATE(), @MontoPagado, 'AJUSTE', @Referencia, 'Ajuste de abono desde Estado de Cuenta.', 'REGISTRADO', @UsuarioRegistro, GETDATE())",
                                connection, transaction))
                            {
                                cmdInsPago.Parameters.AddWithValue("@IdDocumentoCartera", idDocumentoCartera);
                                cmdInsPago.Parameters.AddWithValue("@IdCliente", idCliente);
                                cmdInsPago.Parameters.AddWithValue("@MontoPagado", diferenciaCobranza);
                                cmdInsPago.Parameters.AddWithValue("@Referencia", "EC-" + idDocumentoCartera);
                                cmdInsPago.Parameters.AddWithValue("@UsuarioRegistro", usuarioId > 0 ? (object)usuarioId : DBNull.Value);
                                cmdInsPago.ExecuteNonQuery();
                            }
                        }
                        else if (diferenciaCobranza < 0m)
                        {
                            decimal porReducir = -diferenciaCobranza;
                            var pagos = new List<KeyValuePair<int, decimal>>();
                            using (SqlCommand cmdPagos = new SqlCommand(
                                @"SELECT IdPago, CAST(ISNULL(MontoPagado, 0) AS DECIMAL(18,2)) AS MontoPagado
                                  FROM dbo.CobranzaPago
                                  WHERE IdDocumentoCartera = @IdDoc
                                    AND ISNULL(Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                                  ORDER BY CASE WHEN MetodoPago = 'AJUSTE' THEN 0 ELSE 1 END, IdPago DESC",
                                connection, transaction))
                            {
                                cmdPagos.Parameters.AddWithValue("@IdDoc", idDocumentoCartera);
                                using (SqlDataReader r = cmdPagos.ExecuteReader())
                                {
                                    while (r.Read())
                                        pagos.Add(new KeyValuePair<int, decimal>(Convert.ToInt32(r["IdPago"]), Convert.ToDecimal(r["MontoPagado"])));
                                }
                            }

                            foreach (var pago in pagos)
                            {
                                if (porReducir <= 0m)
                                    break;

                                if (pago.Value <= porReducir)
                                {
                                    using (SqlCommand cmdAnu = new SqlCommand(
                                        @"UPDATE dbo.CobranzaPago
                                          SET Estado = 'ANULADO',
                                              Observacion = LEFT(ISNULL(Observacion, '') + ' [Anulado por ajuste en Estado de Cuenta]', 500)
                                          WHERE IdPago = @IdPago",
                                        connection, transaction))
                                    {
                                        cmdAnu.Parameters.AddWithValue("@IdPago", pago.Key);
                                        cmdAnu.ExecuteNonQuery();
                                    }
                                    porReducir -= pago.Value;
                                }
                                else
                                {
                                    decimal restante = pago.Value - porReducir;
                                    using (SqlCommand cmdRed = new SqlCommand(
                                        @"UPDATE dbo.CobranzaPago
                                          SET MontoPagado = @Monto,
                                              Observacion = LEFT(ISNULL(Observacion, '') + ' [Ajustado desde Estado de Cuenta]', 500)
                                          WHERE IdPago = @IdPago",
                                        connection, transaction))
                                    {
                                        cmdRed.Parameters.AddWithValue("@Monto", restante);
                                        cmdRed.Parameters.AddWithValue("@IdPago", pago.Key);
                                        cmdRed.ExecuteNonQuery();
                                    }
                                    porReducir = 0m;
                                }
                            }
                        }

                        decimal saldoBase = Math.Max(0m, nuevaDeuda - anticipo - montoPagadoSistema);
                        decimal nuevoSaldo = Math.Max(0m, saldoBase - montoPagadoCobranzaObjetivo - montoCondonado);

                        string nuevoEstado;
                        if (nuevoSaldo <= 0m)
                            nuevoEstado = "COBRADO_TOTAL";
                        else if (estadoActual == "ACUERDO_INCUMPLIDO" || estadoActual == "ACUERDO_ACTIVO"
                            || estadoActual == "PROMESA_INCUMPLIDA" || estadoActual == "PROMESA_ACTIVA"
                            || estadoActual == "SUSPENDIDO" || estadoActual == "CANCELADO")
                            nuevoEstado = estadoActual;
                        else if (nuevoAbono > 0m)
                            nuevoEstado = "COBRADO_PARCIAL";
                        else
                            nuevoEstado = "PENDIENTE";

                        using (SqlCommand cmdDocUpd = new SqlCommand(
                            @"UPDATE dbo.CobranzaDocumento
                              SET MontoOriginal = @NuevaDeuda,
                                  MontoPagado = @NuevoAbono,
                                  SaldoPendiente = @NuevoSaldo,
                                  EstadoCobranza = @NuevoEstado,
                                  FechaActualizacion = GETDATE()
                              WHERE IdDocumentoCartera = @IdDoc",
                            connection, transaction))
                        {
                            cmdDocUpd.Parameters.AddWithValue("@NuevaDeuda", nuevaDeuda);
                            cmdDocUpd.Parameters.AddWithValue("@NuevoAbono", nuevoAbono);
                            cmdDocUpd.Parameters.AddWithValue("@NuevoSaldo", nuevoSaldo);
                            cmdDocUpd.Parameters.AddWithValue("@NuevoEstado", nuevoEstado);
                            cmdDocUpd.Parameters.AddWithValue("@IdDoc", idDocumentoCartera);
                            cmdDocUpd.ExecuteNonQuery();
                        }

                        transaction.Commit();
                    }
                    catch
                    {
                        try { transaction.Rollback(); } catch { }
                        throw;
                    }
                }
            }

            RecalcularCuotasDocumento(idDocumentoCartera);
            mensaje = "Deuda y abono actualizados correctamente.";
            return true;
        }

        public CobranzaAnalisisResult ObtenerAnalisisGestionYRecuperacion(CobranzaFiltro filtro, DateTime desde, DateTime hasta, DateTime hoyEcuador)
        {
            CobranzaAnalisisResult resultado = new CobranzaAnalisisResult
            {
                Desde = desde.Date,
                Hasta = hasta.Date
            };

            if (!VistaCobranzaDisponible())
                return resultado;

            SincronizarDocumentos();

            bool tienePagos = ExisteObjeto("dbo.CobranzaPago", "U");
            bool tieneValidacion = ExisteObjeto("dbo.CobranzaPagoValidacion", "U");
            bool tieneGestiones = ExisteObjeto("dbo.CobranzaGestion", "U");
            bool tieneRecordatorios = ExisteObjeto("dbo.CobranzaRecordatorio", "U");
            bool tienePromesas = ExisteObjeto("dbo.CobranzaPromesaPago", "U");
            bool tieneAcuerdos = ExisteObjeto("dbo.CobranzaAcuerdoPago", "U");

            DateTime fechaDesde = desde.Date;
            DateTime fechaHastaExcl = hasta.Date.AddDays(1);
            DateTime hoyEc = hoyEcuador.Date;

            // 1. Cartera pendiente actual y clientes con saldo pendiente (respetando filtros universales)
            {
                StringBuilder sql = new StringBuilder(@"
                    SELECT
                        CAST(ISNULL(SUM(CASE WHEN c.SaldoPendiente > 0 THEN c.SaldoPendiente ELSE 0 END), 0) AS DECIMAL(18,2)) AS CarteraPendiente,
                        COUNT(DISTINCT CASE WHEN c.SaldoPendiente > 0 THEN c.IdCliente ELSE NULL END) AS ClientesConSaldo
                    FROM dbo.vw_CobranzaCartera c
                    WHERE 1 = 1");
                List<SqlParameter> p = new List<SqlParameter>();
                AgregarFiltrosKpiSinFecha(sql, p, filtro, "c");
                DataTable dt = EjecutarTabla(sql.ToString(), p);
                if (dt.Rows.Count > 0)
                {
                    resultado.CarteraPendienteActual = Convert.ToDecimal(dt.Rows[0]["CarteraPendiente"]);
                    resultado.ClientesConSaldoPendiente = Convert.ToInt32(dt.Rows[0]["ClientesConSaldo"]);
                }
            }

            // 2. Recuperacion efectiva en CobranzaPago (FechaPago en rango, excluyendo ANULADO/ELIMINADO)
            if (tienePagos)
            {
                StringBuilder sql = new StringBuilder(@"
                    SELECT
                        COUNT(*) AS CantAplicados,
                        CAST(ISNULL(SUM(ISNULL(p.MontoPagado, 0)), 0) AS DECIMAL(18,2)) AS MontoRecuperado,
                        COUNT(DISTINCT p.IdCliente) AS ClientesRecuperados
                    FROM dbo.CobranzaPago p
                    INNER JOIN dbo.vw_CobranzaCartera c ON c.IdDocumentoCartera = p.IdDocumentoCartera
                    WHERE ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                      AND p.FechaPago >= @Desde
                      AND p.FechaPago < @HastaExcl");
                List<SqlParameter> p = CrearParametros(
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl));
                AgregarFiltrosKpiSinFecha(sql, p, filtro, "c");
                DataTable dt = EjecutarTabla(sql.ToString(), p);
                if (dt.Rows.Count > 0)
                {
                    resultado.PagosAplicadosDirectosCantidad = Convert.ToInt32(dt.Rows[0]["CantAplicados"]);
                    resultado.MontoRecuperado = Convert.ToDecimal(dt.Rows[0]["MontoRecuperado"]);
                    resultado.ClientesRecuperados = Convert.ToInt32(dt.Rows[0]["ClientesRecuperados"]);
                }

                // Serie de evolucion de cobros (agrupada por dia)
                StringBuilder sqlSerie = new StringBuilder(@"
                    SELECT
                        CAST(p.FechaPago AS DATE) AS Fecha,
                        COUNT(*) AS Cantidad,
                        CAST(ISNULL(SUM(ISNULL(p.MontoPagado, 0)), 0) AS DECIMAL(18,2)) AS Monto
                    FROM dbo.CobranzaPago p
                    INNER JOIN dbo.vw_CobranzaCartera c ON c.IdDocumentoCartera = p.IdDocumentoCartera
                    WHERE ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                      AND p.FechaPago >= @Desde
                      AND p.FechaPago < @HastaExcl");
                List<SqlParameter> pSerie = CrearParametros(
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl));
                AgregarFiltrosKpiSinFecha(sqlSerie, pSerie, filtro, "c");
                sqlSerie.Append(" GROUP BY CAST(p.FechaPago AS DATE) ORDER BY CAST(p.FechaPago AS DATE)");
                DataTable dtSerie = EjecutarTabla(sqlSerie.ToString(), pSerie);
                foreach (DataRow row in dtSerie.Rows)
                {
                    resultado.SerieCobros.Add(new CobranzaAnalisisPuntoSerie
                    {
                        Fecha = Convert.ToDateTime(row["Fecha"]),
                        Cantidad = Convert.ToInt32(row["Cantidad"]),
                        Monto = Convert.ToDecimal(row["Monto"])
                    });
                }

                // Serie historica de obligaciones emitidas en el periodo (para comparar flujo neto)
                StringBuilder sqlEmi = new StringBuilder(@"
                    SELECT
                        CAST(c.FechaEmision AS DATE) AS Fecha,
                        COUNT(*) AS Cantidad,
                        CAST(ISNULL(SUM(ISNULL(c.MontoOriginal, 0)), 0) AS DECIMAL(18,2)) AS Monto
                    FROM dbo.vw_CobranzaCartera c
                    WHERE c.FechaEmision >= @Desde
                      AND c.FechaEmision < @HastaExcl");
                List<SqlParameter> pEmi = CrearParametros(
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl));
                AgregarFiltrosKpiSinFecha(sqlEmi, pEmi, filtro, "c");
                sqlEmi.Append(" GROUP BY CAST(c.FechaEmision AS DATE) ORDER BY CAST(c.FechaEmision AS DATE)");
                DataTable dtEmi = EjecutarTabla(sqlEmi.ToString(), pEmi);
                foreach (DataRow row in dtEmi.Rows)
                {
                    resultado.SerieObligacionesEmitidas.Add(new CobranzaAnalisisPuntoSerie
                    {
                        Fecha = Convert.ToDateTime(row["Fecha"]),
                        Cantidad = Convert.ToInt32(row["Cantidad"]),
                        Monto = Convert.ToDecimal(row["Monto"])
                    });
                }
            }

            // 3. Pagos registrados vs aprobados vs stand-by vs eliminados en CobranzaPagoValidacion
            if (tieneValidacion)
            {
                bool tieneFiltroCartera = TieneFiltroCartera(filtro);
                List<SqlParameter> pValCli = new List<SqlParameter>();
                string joinCarteraVal = string.Empty;
                if (tieneFiltroCartera)
                {
                    joinCarteraVal = @"INNER JOIN (
                            SELECT DISTINCT c.IdCliente
                            FROM dbo.vw_CobranzaCartera c
                            WHERE 1 = 1" + ConstruirClausulaFiltroCliente(filtro, out pValCli) + @"
                        ) cf ON cf.IdCliente = v.IdCliente";
                }
                List<SqlParameter> pVal = new List<SqlParameter>();

                // Registrados por FechaRegistro en el periodo
                string sqlValReg = @"
                    SELECT
                        UPPER(LTRIM(RTRIM(ISNULL(v.Estado, 'STAND_BY')))) AS Estado,
                        COUNT(*) AS Cantidad,
                        CAST(ISNULL(SUM(ISNULL(v.MontoPagado, 0)), 0) AS DECIMAL(18,2)) AS Monto
                    FROM dbo.CobranzaPagoValidacion v
                    " + joinCarteraVal + @"
                    WHERE v.FechaRegistro >= @Desde
                      AND v.FechaRegistro < @HastaExcl
                    GROUP BY UPPER(LTRIM(RTRIM(ISNULL(v.Estado, 'STAND_BY'))))";
                pVal.Add(new SqlParameter("@Desde", fechaDesde));
                pVal.Add(new SqlParameter("@HastaExcl", fechaHastaExcl));
                pVal.AddRange(pValCli);
                DataTable dtValReg = EjecutarTabla(sqlValReg, pVal);
                foreach (DataRow row in dtValReg.Rows)
                {
                    string est = Convert.ToString(row["Estado"]);
                    int cant = Convert.ToInt32(row["Cantidad"]);
                    decimal mto = Convert.ToDecimal(row["Monto"]);
                    resultado.PagosRegistradosCantidad += cant;
                    resultado.PagosRegistradosMonto += mto;
                    if (est == "STAND_BY")
                    {
                        resultado.PagosStandByPeriodoCantidad += cant;
                        resultado.PagosStandByPeriodoMonto += mto;
                    }
                    else if (est == "ELIMINADO")
                    {
                        resultado.PagosEliminadosPeriodoCantidad += cant;
                        resultado.PagosEliminadosPeriodoMonto += mto;
                    }
                }

                // Aprobados por FechaValidacion en el periodo (Estado = 'ASIGNADO')
                List<SqlParameter> pValApr = new List<SqlParameter>
                {
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl)
                };
                if (tieneFiltroCartera)
                {
                    ConstruirClausulaFiltroCliente(filtro, out List<SqlParameter> pTmp);
                    pValApr.AddRange(pTmp);
                }
                string sqlValApr = @"
                    SELECT
                        COUNT(*) AS Cantidad,
                        CAST(ISNULL(SUM(ISNULL(v.MontoPagado, 0)), 0) AS DECIMAL(18,2)) AS Monto
                    FROM dbo.CobranzaPagoValidacion v
                    " + joinCarteraVal + @"
                    WHERE UPPER(LTRIM(RTRIM(ISNULL(v.Estado, '')))) = 'ASIGNADO'
                      AND v.FechaValidacion >= @Desde
                      AND v.FechaValidacion < @HastaExcl";
                DataTable dtValApr = EjecutarTabla(sqlValApr, pValApr);
                if (dtValApr.Rows.Count > 0)
                {
                    resultado.PagosAprobadosCantidad = Convert.ToInt32(dtValApr.Rows[0]["Cantidad"]);
                    resultado.PagosAprobadosMonto = Convert.ToDecimal(dtValApr.Rows[0]["Monto"]);
                }

                // Stand-by actuales pendientes de aprobacion (sin corte de fecha, estado operativo)
                List<SqlParameter> pStandNow = new List<SqlParameter>();
                if (tieneFiltroCartera)
                {
                    ConstruirClausulaFiltroCliente(filtro, out List<SqlParameter> pTmpNow);
                    pStandNow.AddRange(pTmpNow);
                }
                string sqlStandNow = @"
                    SELECT
                        COUNT(*) AS Cantidad,
                        CAST(ISNULL(SUM(ISNULL(v.MontoPagado, 0)), 0) AS DECIMAL(18,2)) AS Monto
                    FROM dbo.CobranzaPagoValidacion v
                    " + joinCarteraVal + @"
                    WHERE UPPER(LTRIM(RTRIM(ISNULL(v.Estado, 'STAND_BY')))) = 'STAND_BY'";
                DataTable dtStandNow = EjecutarTabla(sqlStandNow, pStandNow);
                if (dtStandNow.Rows.Count > 0)
                {
                    resultado.PagosPendientesAprobacionActualCantidad = Convert.ToInt32(dtStandNow.Rows[0]["Cantidad"]);
                    resultado.PagosPendientesAprobacionActualMonto = Convert.ToDecimal(dtStandNow.Rows[0]["Monto"]);
                }
            }

            // 4. Estadisticas de gestion en CobranzaGestion (por FechaGestion en el periodo)
            if (tieneGestiones)
            {
                string joinPagosCliente = tienePagos
                    ? @"LEFT JOIN (
                            SELECT DISTINCT p.IdCliente
                            FROM dbo.CobranzaPago p
                            WHERE ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                              AND p.FechaPago >= @Desde
                              AND p.FechaPago < @HastaExcl
                        ) pg ON pg.IdCliente = g.IdCliente"
                    : "LEFT JOIN (SELECT CAST(NULL AS INT) AS IdCliente WHERE 1 = 0) pg ON 1 = 0";

                StringBuilder sqlG = new StringBuilder(@"
                    SELECT
                        UPPER(LTRIM(RTRIM(ISNULL(g.TipoGestion, 'OTRO')))) AS TipoGestion,
                        COUNT(*) AS Total,
                        SUM(CASE WHEN pg.IdCliente IS NULL THEN 1 ELSE 0 END) AS SinRecuperacion
                    FROM dbo.CobranzaGestion g
                    LEFT JOIN dbo.vw_CobranzaCartera c ON c.IdDocumentoCartera = g.IdDocumentoCartera
                    " + joinPagosCliente + @"
                    WHERE g.FechaGestion >= @Desde
                      AND g.FechaGestion < @HastaExcl");
                List<SqlParameter> pG = CrearParametros(
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl));
                AgregarFiltrosKpiSinFecha(sqlG, pG, filtro, "c");
                sqlG.Append(" GROUP BY UPPER(LTRIM(RTRIM(ISNULL(g.TipoGestion, 'OTRO'))))");
                DataTable dtG = EjecutarTabla(sqlG.ToString(), pG);
                foreach (DataRow row in dtG.Rows)
                {
                    string tipo = Convert.ToString(row["TipoGestion"]);
                    int tot = Convert.ToInt32(row["Total"]);
                    int sinRec = Convert.ToInt32(row["SinRecuperacion"]);
                    resultado.GestionesRealizadas += tot;
                    resultado.GestionesSinRecuperacion += sinRec;

                    if (tipo == "WHATSAPP")
                    {
                        resultado.WhatsAppRegistrados += tot;
                        resultado.ComunicacionesRegistradas += tot;
                    }
                    else if (tipo == "CORREO")
                    {
                        resultado.CorreosRegistrados += tot;
                        resultado.ComunicacionesRegistradas += tot;
                    }
                    else if (tipo == "LLAMADA")
                    {
                        resultado.LlamadasRegistradas += tot;
                        resultado.ComunicacionesRegistradas += tot;
                    }
                    else if (tipo == "ESTADO_CUENTA")
                    {
                        resultado.ComunicacionesRegistradas += tot;
                    }
                    else if (tipo == "NOTA_INTERNA")
                    {
                        resultado.NotasInternas += tot;
                    }
                }
            }

            // 5. Recordatorios
            if (tieneRecordatorios)
            {
                StringBuilder sqlR = new StringBuilder(@"
                    SELECT
                        SUM(CASE WHEN r.FechaRegistro >= @Desde AND r.FechaRegistro < @HastaExcl THEN 1 ELSE 0 END) AS CreadosPeriodo,
                        SUM(CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(r.Estado, 'PENDIENTE')))) = 'PENDIENTE' THEN 1 ELSE 0 END) AS PendientesActuales
                    FROM dbo.CobranzaRecordatorio r
                    LEFT JOIN dbo.vw_CobranzaCartera c ON c.IdDocumentoCartera = r.IdDocumentoCartera
                    WHERE r.Activo = 1");
                List<SqlParameter> pR = CrearParametros(
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl));
                AgregarFiltrosKpiSinFecha(sqlR, pR, filtro, "c");
                DataTable dtR = EjecutarTabla(sqlR.ToString(), pR);
                if (dtR.Rows.Count > 0)
                {
                    resultado.RecordatoriosCreados = dtR.Rows[0]["CreadosPeriodo"] == DBNull.Value ? 0 : Convert.ToInt32(dtR.Rows[0]["CreadosPeriodo"]);
                    resultado.RecordatoriosPendientes = dtR.Rows[0]["PendientesActuales"] == DBNull.Value ? 0 : Convert.ToInt32(dtR.Rows[0]["PendientesActuales"]);
                }
            }

            // 6. Promesas y Acuerdos
            if (tienePromesas)
            {
                StringBuilder sqlP = new StringBuilder(@"
                    SELECT
                        SUM(CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(pr.Estado, '')))) = 'CUMPLIDA'
                                  AND ISNULL(pr.FechaCumplimiento, pr.FechaPromesa) >= @Desde
                                  AND ISNULL(pr.FechaCumplimiento, pr.FechaPromesa) < @HastaExcl THEN 1 ELSE 0 END) AS CumplidasPeriodo,
                        SUM(CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(pr.Estado, '')))) = 'INCUMPLIDA'
                                  AND pr.FechaPromesa >= @Desde
                                  AND pr.FechaPromesa < @HastaExcl THEN 1 ELSE 0 END) AS IncumplidasPeriodo,
                        SUM(CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(pr.Estado, '')))) IN ('VIGENTE', 'PENDIENTE')
                                  AND CAST(pr.FechaPromesa AS DATE) >= @HoyEc
                                  AND CAST(pr.FechaPromesa AS DATE) <= DATEADD(DAY, 3, @HoyEc) THEN 1 ELSE 0 END) AS ProximasVencer3D
                    FROM dbo.CobranzaPromesaPago pr
                    LEFT JOIN dbo.vw_CobranzaCartera c ON c.IdDocumentoCartera = pr.IdDocumentoCartera
                    WHERE pr.Activo = 1");
                List<SqlParameter> pP = CrearParametros(
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl),
                    new SqlParameter("@HoyEc", hoyEc));
                AgregarFiltrosKpiSinFecha(sqlP, pP, filtro, "c");
                DataTable dtP = EjecutarTabla(sqlP.ToString(), pP);
                if (dtP.Rows.Count > 0)
                {
                    resultado.CompromisosCumplidos += dtP.Rows[0]["CumplidasPeriodo"] == DBNull.Value ? 0 : Convert.ToInt32(dtP.Rows[0]["CumplidasPeriodo"]);
                    resultado.PromesasIncumplidas = dtP.Rows[0]["IncumplidasPeriodo"] == DBNull.Value ? 0 : Convert.ToInt32(dtP.Rows[0]["IncumplidasPeriodo"]);
                    resultado.PromesasProximasVencer = dtP.Rows[0]["ProximasVencer3D"] == DBNull.Value ? 0 : Convert.ToInt32(dtP.Rows[0]["ProximasVencer3D"]);
                }
            }

            if (tieneAcuerdos)
            {
                StringBuilder sqlA = new StringBuilder(@"
                    SELECT
                        SUM(CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(a.Estado, '')))) = 'ACTIVO' THEN 1 ELSE 0 END) AS Activos,
                        SUM(CASE WHEN UPPER(LTRIM(RTRIM(ISNULL(a.Estado, '')))) = 'CUMPLIDO'
                                  AND a.FechaRegistro >= @Desde
                                  AND a.FechaRegistro < @HastaExcl THEN 1 ELSE 0 END) AS CumplidosPeriodo
                    FROM dbo.CobranzaAcuerdoPago a
                    LEFT JOIN dbo.vw_CobranzaCartera c ON c.IdDocumentoCartera = a.IdDocumentoCartera
                    WHERE a.Activo = 1");
                List<SqlParameter> pA = CrearParametros(
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl));
                AgregarFiltrosKpiSinFecha(sqlA, pA, filtro, "c");
                DataTable dtA = EjecutarTabla(sqlA.ToString(), pA);
                if (dtA.Rows.Count > 0)
                {
                    resultado.AcuerdosActivos = dtA.Rows[0]["Activos"] == DBNull.Value ? 0 : Convert.ToInt32(dtA.Rows[0]["Activos"]);
                    resultado.CompromisosCumplidos += dtA.Rows[0]["CumplidosPeriodo"] == DBNull.Value ? 0 : Convert.ToInt32(dtA.Rows[0]["CumplidosPeriodo"]);
                }
            }

            // 7. Tabla agregada de seguimiento por cliente (Top 25, cero N+1)
            {
                StringBuilder sqlCli = new StringBuilder(@"
                    ;WITH CarteraCli AS
                    (
                        SELECT
                            c.IdCliente,
                            MAX(c.Cliente) AS Cliente,
                            MAX(c.Identificacion) AS Identificacion,
                            CAST(ISNULL(SUM(CASE WHEN c.SaldoPendiente > 0 THEN c.SaldoPendiente ELSE 0 END), 0) AS DECIMAL(18,2)) AS SaldoPendiente
                        FROM dbo.vw_CobranzaCartera c
                        WHERE 1 = 1");
                List<SqlParameter> pCli = CrearParametros(
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl));
                AgregarFiltrosKpiSinFecha(sqlCli, pCli, filtro, "c");
                sqlCli.Append(@"
                        GROUP BY c.IdCliente
                    )
                    SELECT TOP 25
                        cc.IdCliente,
                        cc.Cliente,
                        cc.Identificacion,
                        cc.SaldoPendiente,
                        " + (tienePagos ? @"CAST(ISNULL((SELECT SUM(ISNULL(p.MontoPagado, 0)) FROM dbo.CobranzaPago p WHERE p.IdCliente = cc.IdCliente AND ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO') AND p.FechaPago >= @Desde AND p.FechaPago < @HastaExcl), 0) AS DECIMAL(18,2))" : "CAST(0 AS DECIMAL(18,2))") + @" AS MontoRecuperado,
                        " + (tieneGestiones ? @"(SELECT TOP 1 g.FechaGestion FROM dbo.CobranzaGestion g WHERE g.IdCliente = cc.IdCliente ORDER BY g.FechaGestion DESC)" : "CAST(NULL AS DATETIME)") + @" AS UltimaGestionFecha,
                        " + (tieneGestiones ? @"(SELECT TOP 1 g.TipoGestion FROM dbo.CobranzaGestion g WHERE g.IdCliente = cc.IdCliente ORDER BY g.FechaGestion DESC)" : "CAST(NULL AS NVARCHAR(60))") + @" AS UltimaGestionTipo,
                        " + (tieneValidacion ? @"(SELECT TOP 1 v.FechaRegistro FROM dbo.CobranzaPagoValidacion v WHERE v.IdCliente = cc.IdCliente ORDER BY v.FechaRegistro DESC)" : "CAST(NULL AS DATETIME)") + @" AS UltimoPagoFecha,
                        " + (tieneValidacion ? @"(SELECT TOP 1 v.Estado FROM dbo.CobranzaPagoValidacion v WHERE v.IdCliente = cc.IdCliente ORDER BY v.FechaRegistro DESC)" : "CAST(NULL AS NVARCHAR(30))") + @" AS UltimoPagoEstado,
                        " + (tieneGestiones ? @"(SELECT TOP 1 g.ProximaFechaGestion FROM dbo.CobranzaGestion g WHERE g.IdCliente = cc.IdCliente AND g.ProximaFechaGestion IS NOT NULL ORDER BY g.FechaGestion DESC)" : "CAST(NULL AS DATETIME)") + @" AS ProximaAccionFecha
                    FROM CarteraCli cc
                    WHERE cc.SaldoPendiente > 0
                       " + (tienePagos ? " OR EXISTS (SELECT 1 FROM dbo.CobranzaPago p WHERE p.IdCliente = cc.IdCliente AND ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO') AND p.FechaPago >= @Desde AND p.FechaPago < @HastaExcl)" : string.Empty) + @"
                    ORDER BY MontoRecuperado DESC, cc.SaldoPendiente DESC");

                DataTable dtCli = EjecutarTabla(sqlCli.ToString(), pCli);
                foreach (DataRow row in dtCli.Rows)
                {
                    resultado.SeguimientoClientes.Add(new CobranzaAnalisisClienteRow
                    {
                        IdCliente = Convert.ToInt32(row["IdCliente"]),
                        Cliente = Convert.ToString(row["Cliente"]),
                        Identificacion = Convert.ToString(row["Identificacion"]),
                        MontoRecuperado = Convert.ToDecimal(row["MontoRecuperado"]),
                        SaldoPendiente = Convert.ToDecimal(row["SaldoPendiente"]),
                        UltimaGestionFecha = row["UltimaGestionFecha"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(row["UltimaGestionFecha"]),
                        UltimaGestionTipo = row["UltimaGestionTipo"] == DBNull.Value ? string.Empty : Convert.ToString(row["UltimaGestionTipo"]),
                        UltimoPagoFecha = row["UltimoPagoFecha"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(row["UltimoPagoFecha"]),
                        UltimoPagoEstado = row["UltimoPagoEstado"] == DBNull.Value ? string.Empty : Convert.ToString(row["UltimoPagoEstado"]),
                        ProximaAccionFecha = row["ProximaAccionFecha"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(row["ProximaAccionFecha"])
                    });
                }
            }

            return resultado;
        }

        private static bool TieneFiltroCartera(CobranzaFiltro filtro)
        {
            if (filtro == null)
                return false;
            return filtro.IdCliente > 0
                || filtro.ResponsableCobranzaId > 0
                || !string.IsNullOrWhiteSpace(filtro.Cliente)
                || !string.IsNullOrWhiteSpace(filtro.Identificacion)
                || !string.IsNullOrWhiteSpace(filtro.TipoCliente);
        }

        private static string ConstruirClausulaFiltroCliente(CobranzaFiltro filtro, out List<SqlParameter> parameters)
        {
            StringBuilder sb = new StringBuilder();
            parameters = new List<SqlParameter>();
            AgregarFiltrosKpiSinFecha(sb, parameters, filtro, "c");
            return sb.ToString();
        }

        public DataTable ObtenerCatalogoServiciosAnalisis()
        {
            DataTable tabla = new DataTable();
            tabla.Columns.Add("IdServicio", typeof(int));
            tabla.Columns.Add("Descripcion", typeof(string));

            if (!EsquemaCobranzaDisponible() || !ExisteObjeto("dbo.GTSERVICIOS", "U") || !ExisteObjeto("dbo.GTCLIENTESSERVICIOS", "U"))
                return tabla;

            return EjecutarTabla(
                @"SELECT DISTINCT
                        s.idServicio AS IdServicio,
                        LTRIM(RTRIM(s.descripcion)) AS Descripcion
                  FROM dbo.CobranzaDocumento d
                  INNER JOIN dbo.GTCLIENTESSERVICIOS cs
                          ON cs.sec = d.IdOrigen
                         AND d.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                  INNER JOIN dbo.GTSERVICIOS s
                          ON s.idServicio = cs.idServicio
                  WHERE (d.Activo = 1 OR d.MontoPagado > 0)
                    AND NULLIF(LTRIM(RTRIM(s.descripcion)), '') IS NOT NULL
                  ORDER BY LTRIM(RTRIM(s.descripcion))",
                null);
        }

        public CobranzaComparativoResult ObtenerAnalisisComparativoServicios(
            CobranzaFiltro filtro,
            DateTime desde,
            DateTime hasta,
            int idServicio,
            bool modoCohorte)
        {
            CobranzaComparativoResult res = new CobranzaComparativoResult
            {
                Desde = desde.Date,
                Hasta = hasta.Date,
                ModoCohorte = modoCohorte
            };

            if (!VistaCobranzaDisponible())
                return res;

            SincronizarDocumentos();

            bool tienePagos = ExisteObjeto("dbo.CobranzaPago", "U");
            bool tieneServicios = ExisteObjeto("dbo.GTCLIENTESSERVICIOS", "U") && ExisteObjeto("dbo.GTSERVICIOS", "U");
            DateTime fechaDesde = desde.Date;
            DateTime fechaHastaExcl = hasta.Date.AddDays(1);

            string joinServicio = tieneServicios
                ? @"LEFT JOIN dbo.GTCLIENTESSERVICIOS cs ON cs.sec = c.IdOrigen AND c.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                    LEFT JOIN dbo.GTSERVICIOS srv ON srv.idServicio = cs.idServicio"
                : string.Empty;
            string filtroServicioSql = (tieneServicios && idServicio > 0)
                ? " AND cs.idServicio = @IdServicio"
                : string.Empty;

            // 1. Resumen de ventas (por FechaEmision en rango), pendiente y conversion de documentos
            {
                StringBuilder sql = new StringBuilder(@"
                    SELECT
                        SUM(CASE WHEN c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl THEN 1 ELSE 0 END) AS VentasCantidad,
                        CAST(ISNULL(SUM(CASE WHEN c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl THEN ISNULL(c.MontoOriginal, 0) ELSE 0 END), 0) AS DECIMAL(18,2)) AS VentasMonto,
                        SUM(CASE WHEN " + (modoCohorte ? "c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl AND " : "") + @"c.SaldoPendiente > 0 THEN 1 ELSE 0 END) AS PendienteCantidad,
                        CAST(ISNULL(SUM(CASE WHEN " + (modoCohorte ? "c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl AND " : "") + @"c.SaldoPendiente > 0 THEN c.SaldoPendiente ELSE 0 END), 0) AS DECIMAL(18,2)) AS PendienteMonto,
                        SUM(CASE WHEN c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl AND c.SaldoPendiente <= 0 THEN 1 ELSE 0 END) AS DocsTotalCobrados,
                        SUM(CASE WHEN c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl AND c.SaldoPendiente > 0 AND ISNULL(c.MontoPagado, 0) > 0 THEN 1 ELSE 0 END) AS DocsPagoParcial,
                        SUM(CASE WHEN c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl AND c.SaldoPendiente > 0 AND ISNULL(c.MontoPagado, 0) <= 0 THEN 1 ELSE 0 END) AS DocsSinCobro
                    FROM dbo.vw_CobranzaCartera c
                    " + joinServicio + @"
                    WHERE 1 = 1" + filtroServicioSql);
                List<SqlParameter> p = CrearParametros(
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl));
                if (tieneServicios && idServicio > 0)
                    p.Add(new SqlParameter("@IdServicio", idServicio));
                AgregarFiltrosKpiSinFecha(sql, p, filtro, "c");

                DataTable dt = EjecutarTabla(sql.ToString(), p);
                if (dt.Rows.Count > 0)
                {
                    DataRow r = dt.Rows[0];
                    res.VentasCantidad = r["VentasCantidad"] == DBNull.Value ? 0 : Convert.ToInt32(r["VentasCantidad"]);
                    res.VentasMonto = r["VentasMonto"] == DBNull.Value ? 0m : Convert.ToDecimal(r["VentasMonto"]);
                    res.PendienteCantidad = r["PendienteCantidad"] == DBNull.Value ? 0 : Convert.ToInt32(r["PendienteCantidad"]);
                    res.PendienteMonto = r["PendienteMonto"] == DBNull.Value ? 0m : Convert.ToDecimal(r["PendienteMonto"]);
                    res.DocsTotalCobrados = r["DocsTotalCobrados"] == DBNull.Value ? 0 : Convert.ToInt32(r["DocsTotalCobrados"]);
                    res.DocsPagoParcial = r["DocsPagoParcial"] == DBNull.Value ? 0 : Convert.ToInt32(r["DocsPagoParcial"]);
                    res.DocsSinCobro = r["DocsSinCobro"] == DBNull.Value ? 0 : Convert.ToInt32(r["DocsSinCobro"]);
                }
            }

            // 2. Serie diaria de ventas y saldo pendiente por FechaEmision
            {
                StringBuilder sql = new StringBuilder(@"
                    SELECT
                        CAST(c.FechaEmision AS DATE) AS Fecha,
                        COUNT(*) AS Cantidad,
                        CAST(ISNULL(SUM(ISNULL(c.MontoOriginal, 0)), 0) AS DECIMAL(18,2)) AS VentasMonto,
                        CAST(ISNULL(SUM(CASE WHEN c.SaldoPendiente > 0 THEN c.SaldoPendiente ELSE 0 END), 0) AS DECIMAL(18,2)) AS PendienteMonto
                    FROM dbo.vw_CobranzaCartera c
                    " + joinServicio + @"
                    WHERE c.FechaEmision >= @Desde
                      AND c.FechaEmision < @HastaExcl" + filtroServicioSql);
                List<SqlParameter> p = CrearParametros(
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl));
                if (tieneServicios && idServicio > 0)
                    p.Add(new SqlParameter("@IdServicio", idServicio));
                AgregarFiltrosKpiSinFecha(sql, p, filtro, "c");
                sql.Append(" GROUP BY CAST(c.FechaEmision AS DATE) ORDER BY CAST(c.FechaEmision AS DATE)");

                DataTable dt = EjecutarTabla(sql.ToString(), p);
                foreach (DataRow r in dt.Rows)
                {
                    DateTime f = Convert.ToDateTime(r["Fecha"]);
                    int cant = Convert.ToInt32(r["Cantidad"]);
                    res.SerieVentas.Add(new CobranzaAnalisisPuntoSerie
                    {
                        Fecha = f,
                        Cantidad = cant,
                        Monto = Convert.ToDecimal(r["VentasMonto"])
                    });
                    res.SeriePendiente.Add(new CobranzaAnalisisPuntoSerie
                    {
                        Fecha = f,
                        Cantidad = cant,
                        Monto = Convert.ToDecimal(r["PendienteMonto"])
                    });
                }
            }

            // 3. Cobros efectivos en CobranzaPago (Actividad por FechaPago vs Cohorte por FechaEmision)
            if (tienePagos)
            {
                string filtroFechaCobro = modoCohorte
                    ? " AND c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl "
                    : " AND p.FechaPago >= @Desde AND p.FechaPago < @HastaExcl ";
                string grupoFecha = modoCohorte ? "CAST(c.FechaEmision AS DATE)" : "CAST(p.FechaPago AS DATE)";

                StringBuilder sql = new StringBuilder(@"
                    SELECT
                        COUNT(DISTINCT p.IdDocumentoCartera) AS DocsConCobro,
                        CAST(ISNULL(SUM(ISNULL(p.MontoPagado, 0)), 0) AS DECIMAL(18,2)) AS CobrosMonto
                    FROM dbo.CobranzaPago p
                    INNER JOIN dbo.vw_CobranzaCartera c ON c.IdDocumentoCartera = p.IdDocumentoCartera
                    " + joinServicio + @"
                    WHERE ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')"
                    + filtroFechaCobro + filtroServicioSql);
                List<SqlParameter> p = CrearParametros(
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl));
                if (tieneServicios && idServicio > 0)
                    p.Add(new SqlParameter("@IdServicio", idServicio));
                AgregarFiltrosKpiSinFecha(sql, p, filtro, "c");

                DataTable dt = EjecutarTabla(sql.ToString(), p);
                if (dt.Rows.Count > 0)
                {
                    res.CobrosDocumentosCantidad = dt.Rows[0]["DocsConCobro"] == DBNull.Value ? 0 : Convert.ToInt32(dt.Rows[0]["DocsConCobro"]);
                    res.CobrosMonto = dt.Rows[0]["CobrosMonto"] == DBNull.Value ? 0m : Convert.ToDecimal(dt.Rows[0]["CobrosMonto"]);
                }

                StringBuilder sqlSerie = new StringBuilder(@"
                    SELECT
                        " + grupoFecha + @" AS Fecha,
                        COUNT(DISTINCT p.IdDocumentoCartera) AS Cantidad,
                        CAST(ISNULL(SUM(ISNULL(p.MontoPagado, 0)), 0) AS DECIMAL(18,2)) AS Monto
                    FROM dbo.CobranzaPago p
                    INNER JOIN dbo.vw_CobranzaCartera c ON c.IdDocumentoCartera = p.IdDocumentoCartera
                    " + joinServicio + @"
                    WHERE ISNULL(p.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')"
                    + filtroFechaCobro + filtroServicioSql);
                List<SqlParameter> ps = CrearParametros(
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl));
                if (tieneServicios && idServicio > 0)
                    ps.Add(new SqlParameter("@IdServicio", idServicio));
                AgregarFiltrosKpiSinFecha(sqlSerie, ps, filtro, "c");
                sqlSerie.Append(" GROUP BY " + grupoFecha + " ORDER BY " + grupoFecha);

                DataTable dtSerie = EjecutarTabla(sqlSerie.ToString(), ps);
                foreach (DataRow r in dtSerie.Rows)
                {
                    res.SerieCobros.Add(new CobranzaAnalisisPuntoSerie
                    {
                        Fecha = Convert.ToDateTime(r["Fecha"]),
                        Cantidad = Convert.ToInt32(r["Cantidad"]),
                        Monto = Convert.ToDecimal(r["Monto"])
                    });
                }
            }

            // 4. Desglose agregado por servicio (cero N+1)
            if (tieneServicios)
            {
                string subPagos = tienePagos
                    ? @"LEFT JOIN (
                            SELECT
                                ISNULL(cs2.idServicio, 0) AS IdServicio,
                                COUNT(DISTINCT p2.IdDocumentoCartera) AS DocsConCobro,
                                CAST(ISNULL(SUM(ISNULL(p2.MontoPagado, 0)), 0) AS DECIMAL(18,2)) AS CobrosMonto
                            FROM dbo.CobranzaPago p2
                            INNER JOIN dbo.vw_CobranzaCartera c2 ON c2.IdDocumentoCartera = p2.IdDocumentoCartera
                            LEFT JOIN dbo.GTCLIENTESSERVICIOS cs2 ON cs2.sec = c2.IdOrigen AND c2.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                            WHERE ISNULL(p2.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')
                              AND " + (modoCohorte ? "c2.FechaEmision >= @Desde AND c2.FechaEmision < @HastaExcl" : "p2.FechaPago >= @Desde AND p2.FechaPago < @HastaExcl") + @"
                            GROUP BY ISNULL(cs2.idServicio, 0)
                        ) pag ON pag.IdServicio = ISNULL(cs.idServicio, 0)"
                    : string.Empty;

                StringBuilder sqlSrv = new StringBuilder(@"
                    SELECT
                        ISNULL(cs.idServicio, 0) AS IdServicio,
                        ISNULL(NULLIF(LTRIM(RTRIM(MAX(srv.descripcion))), ''), 'Otros / Sin servicio') AS Servicio,
                        SUM(CASE WHEN c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl THEN 1 ELSE 0 END) AS VentasCantidad,
                        CAST(ISNULL(SUM(CASE WHEN c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl THEN ISNULL(c.MontoOriginal, 0) ELSE 0 END), 0) AS DECIMAL(18,2)) AS VentasMonto,
                        " + (tienePagos ? "ISNULL(MAX(pag.DocsConCobro), 0)" : "0") + @" AS CobrosDocs,
                        " + (tienePagos ? "ISNULL(MAX(pag.CobrosMonto), 0)" : "CAST(0 AS DECIMAL(18,2))") + @" AS CobrosMonto,
                        CAST(ISNULL(SUM(CASE WHEN " + (modoCohorte ? "c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl AND " : "") + @"c.SaldoPendiente > 0 THEN c.SaldoPendiente ELSE 0 END), 0) AS DECIMAL(18,2)) AS PendienteMonto,
                        SUM(CASE WHEN c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl AND c.SaldoPendiente <= 0 THEN 1 ELSE 0 END) AS DocsTotalCobrados,
                        SUM(CASE WHEN c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl AND c.SaldoPendiente > 0 AND ISNULL(c.MontoPagado, 0) > 0 THEN 1 ELSE 0 END) AS DocsPagoParcial,
                        SUM(CASE WHEN c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl AND c.SaldoPendiente > 0 AND ISNULL(c.MontoPagado, 0) <= 0 THEN 1 ELSE 0 END) AS DocsSinCobro
                    FROM dbo.vw_CobranzaCartera c
                    " + joinServicio + @"
                    " + subPagos + @"
                    WHERE 1 = 1" + filtroServicioSql);
                List<SqlParameter> pSrv = CrearParametros(
                    new SqlParameter("@Desde", fechaDesde),
                    new SqlParameter("@HastaExcl", fechaHastaExcl));
                if (idServicio > 0)
                    pSrv.Add(new SqlParameter("@IdServicio", idServicio));
                AgregarFiltrosKpiSinFecha(sqlSrv, pSrv, filtro, "c");
                sqlSrv.Append(@"
                    GROUP BY ISNULL(cs.idServicio, 0)
                    HAVING SUM(CASE WHEN c.FechaEmision >= @Desde AND c.FechaEmision < @HastaExcl THEN 1 ELSE 0 END) > 0
                        OR " + (tienePagos ? "ISNULL(MAX(pag.CobrosMonto), 0) > 0 OR " : "") + @"SUM(CASE WHEN c.SaldoPendiente > 0 THEN 1 ELSE 0 END) > 0
                    ORDER BY VentasMonto DESC, PendienteMonto DESC");

                DataTable dtSrv = EjecutarTabla(sqlSrv.ToString(), pSrv);
                foreach (DataRow r in dtSrv.Rows)
                {
                    res.Servicios.Add(new CobranzaServicioComparativoRow
                    {
                        IdServicio = Convert.ToInt32(r["IdServicio"]),
                        Servicio = Convert.ToString(r["Servicio"]),
                        VentasCantidad = Convert.ToInt32(r["VentasCantidad"]),
                        VentasMonto = Convert.ToDecimal(r["VentasMonto"]),
                        CobrosDocumentosCantidad = Convert.ToInt32(r["CobrosDocs"]),
                        CobrosMonto = Convert.ToDecimal(r["CobrosMonto"]),
                        PendienteMonto = Convert.ToDecimal(r["PendienteMonto"]),
                        DocsTotalCobrados = Convert.ToInt32(r["DocsTotalCobrados"]),
                        DocsPagoParcial = Convert.ToInt32(r["DocsPagoParcial"]),
                        DocsSinCobro = Convert.ToInt32(r["DocsSinCobro"])
                    });
                }
            }

            return res;
        }
    }

    public class CobranzaAnalisisResult
    {
        public DateTime Desde { get; set; }
        public DateTime Hasta { get; set; }
        public decimal MontoRecuperado { get; set; }
        public decimal CarteraPendienteActual { get; set; }
        public int ClientesRecuperados { get; set; }
        public int ClientesConSaldoPendiente { get; set; }
        public int PagosAplicadosDirectosCantidad { get; set; }
        public int PagosRegistradosCantidad { get; set; }
        public decimal PagosRegistradosMonto { get; set; }
        public int PagosAprobadosCantidad { get; set; }
        public decimal PagosAprobadosMonto { get; set; }
        public int PagosStandByPeriodoCantidad { get; set; }
        public decimal PagosStandByPeriodoMonto { get; set; }
        public int PagosEliminadosPeriodoCantidad { get; set; }
        public decimal PagosEliminadosPeriodoMonto { get; set; }
        public int PagosPendientesAprobacionActualCantidad { get; set; }
        public decimal PagosPendientesAprobacionActualMonto { get; set; }
        public int GestionesRealizadas { get; set; }
        public int GestionesSinRecuperacion { get; set; }
        public int ComunicacionesRegistradas { get; set; }
        public int WhatsAppRegistrados { get; set; }
        public int CorreosRegistrados { get; set; }
        public int LlamadasRegistradas { get; set; }
        public int NotasInternas { get; set; }
        public int RecordatoriosCreados { get; set; }
        public int RecordatoriosPendientes { get; set; }
        public int CompromisosCumplidos { get; set; }
        public int PromesasProximasVencer { get; set; }
        public int PromesasIncumplidas { get; set; }
        public int AcuerdosActivos { get; set; }
        public List<CobranzaAnalisisPuntoSerie> SerieCobros { get; set; } = new List<CobranzaAnalisisPuntoSerie>();
        public List<CobranzaAnalisisPuntoSerie> SerieObligacionesEmitidas { get; set; } = new List<CobranzaAnalisisPuntoSerie>();
        public List<CobranzaAnalisisClienteRow> SeguimientoClientes { get; set; } = new List<CobranzaAnalisisClienteRow>();
    }

    public class CobranzaAnalisisPuntoSerie
    {
        public DateTime Fecha { get; set; }
        public int Cantidad { get; set; }
        public decimal Monto { get; set; }
    }

    public class CobranzaAnalisisClienteRow
    {
        public int IdCliente { get; set; }
        public string Cliente { get; set; }
        public string Identificacion { get; set; }
        public decimal MontoRecuperado { get; set; }
        public decimal SaldoPendiente { get; set; }
        public DateTime? UltimaGestionFecha { get; set; }
        public string UltimaGestionTipo { get; set; }
        public DateTime? UltimoPagoFecha { get; set; }
        public string UltimoPagoEstado { get; set; }
        public DateTime? ProximaAccionFecha { get; set; }
    }

    public class CobranzaComparativoResult
    {
        public DateTime Desde { get; set; }
        public DateTime Hasta { get; set; }
        public bool ModoCohorte { get; set; }
        public int VentasCantidad { get; set; }
        public decimal VentasMonto { get; set; }
        public int CobrosDocumentosCantidad { get; set; }
        public decimal CobrosMonto { get; set; }
        public int PendienteCantidad { get; set; }
        public decimal PendienteMonto { get; set; }
        public int DocsTotalCobrados { get; set; }
        public int DocsPagoParcial { get; set; }
        public int DocsSinCobro { get; set; }
        public List<CobranzaAnalisisPuntoSerie> SerieVentas { get; set; } = new List<CobranzaAnalisisPuntoSerie>();
        public List<CobranzaAnalisisPuntoSerie> SerieCobros { get; set; } = new List<CobranzaAnalisisPuntoSerie>();
        public List<CobranzaAnalisisPuntoSerie> SeriePendiente { get; set; } = new List<CobranzaAnalisisPuntoSerie>();
        public List<CobranzaServicioComparativoRow> Servicios { get; set; } = new List<CobranzaServicioComparativoRow>();
    }

    public class CobranzaServicioComparativoRow
    {
        public int IdServicio { get; set; }
        public string Servicio { get; set; }
        public int VentasCantidad { get; set; }
        public decimal VentasMonto { get; set; }
        public int CobrosDocumentosCantidad { get; set; }
        public decimal CobrosMonto { get; set; }
        public decimal PendienteMonto { get; set; }
        public int DocsTotalCobrados { get; set; }
        public int DocsPagoParcial { get; set; }
        public int DocsSinCobro { get; set; }
    }

    public class CobranzaFiltro
    {
        public int IdCliente { get; set; }
        public int ResponsableCobranzaId { get; set; }
        public string BusquedaGeneral { get; set; }
        public string Cliente { get; set; }
        public string Identificacion { get; set; }
        public int IdServicio { get; set; }
        public string FiltroAgenda { get; set; }
        public bool SoloConEscritos { get; set; }
        public bool SoloSinEscritos { get; set; }
        public string EstadoCobranza { get; set; }
        public string RangoAntiguedad { get; set; }
        public string EstadoMorosidad { get; set; }
        public string TipoCliente { get; set; }
        public DateTime? FechaDesde { get; set; }
        public DateTime? FechaHasta { get; set; }
        public bool ConPromesaActiva { get; set; }
        public bool ConAcuerdoActivo { get; set; }
        public bool SinGestionReciente { get; set; }
    }

    public class CobranzaReporteFiltro
    {
        public string TipoReporte { get; set; }
        public int IdCliente { get; set; }
        public int ResponsableId { get; set; }
        public string Estado { get; set; }
        public DateTime? FechaDesde { get; set; }
        public DateTime? FechaHasta { get; set; }
    }

    public class CobranzaGestionInput
    {
        public int IdDocumentoCartera { get; set; }
        public int IdCliente { get; set; }
        public string TipoGestion { get; set; }
        public string Resultado { get; set; }
        public string Observacion { get; set; }
        public DateTime? ProximaFechaGestion { get; set; }
        public string EvidenciaUrl { get; set; }
        public int UsuarioGestion { get; set; }
        public DateTime? FechaPromesa { get; set; }
        public decimal MontoPrometido { get; set; }
        public decimal MontoAcuerdo { get; set; }
        public decimal MontoInicial { get; set; }
        public int NumeroCuotas { get; set; }
        public DateTime? FechaRecordatorio { get; set; }
        public string AsuntoRecordatorio { get; set; }
    }

    public class CobranzaPromesaInput
    {
        public int IdPromesaAnterior { get; set; }
        public int IdDocumentoCartera { get; set; }
        public int IdCliente { get; set; }
        public DateTime FechaPromesa { get; set; }
        public decimal MontoPrometido { get; set; }
        public string Estado { get; set; }
        public string Observacion { get; set; }
        public DateTime? FechaCumplimiento { get; set; }
        public string MotivoIncumplimiento { get; set; }
        public int UsuarioRegistro { get; set; }
    }

    public class CobranzaAcuerdoInput
    {
        public int IdDocumentoCartera { get; set; }
        public int IdCliente { get; set; }
        public decimal MontoTotal { get; set; }
        public decimal MontoInicial { get; set; }
        public int NumeroCuotas { get; set; }
        public DateTime FechaInicio { get; set; }
        public string Estado { get; set; }
        public string Observacion { get; set; }
        public int UsuarioRegistro { get; set; }
    }

    public class CobranzaRecordatorioInput
    {
        public int IdDocumentoCartera { get; set; }
        public int IdCliente { get; set; }
        public DateTime FechaRecordatorio { get; set; }
        public string Asunto { get; set; }
        public string Descripcion { get; set; }
        public string Estado { get; set; }
        public int UsuarioAsignado { get; set; }
        public int UsuarioRegistro { get; set; }
        public bool EsAutomatico { get; set; }
        public string CodigoRegla { get; set; }
        public string Prioridad { get; set; }
        public string EntidadOrigen { get; set; }
        public int IdEntidadOrigen { get; set; }
        public bool OmitirInteraccionCliente360 { get; set; }
    }

    public class CobranzaPagoInput
    {
        public int IdValidacionOrigen { get; set; }
        public int IdDocumentoCartera { get; set; }
        public int IdCliente { get; set; }
        public DateTime FechaPago { get; set; }
        public decimal MontoPagado { get; set; }
        public string MetodoPago { get; set; }
        public string Referencia { get; set; }
        public string Observacion { get; set; }
        public int UsuarioRegistro { get; set; }
        public string NombreArchivo { get; set; }
        public string RutaArchivo { get; set; }
        public string TipoArchivo { get; set; }
        public long TamanoBytes { get; set; }
    }

    internal class PlantillaRecordatorio
    {
        public string Asunto { get; set; }
        public string Cuerpo { get; set; }
    }

    internal class CobranzaPlantillaWhatsapp
    {
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public string Cuerpo { get; set; }
    }
}
