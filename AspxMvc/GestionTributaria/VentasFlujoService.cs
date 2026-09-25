using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;

namespace AspxMvc
{
    public static class VentasFlujoService
    {
        internal const string EstadoPendiente = "PENDIENTE";
        internal const string EstadoIncompleta = "INCOMPLETA";
        internal const string EstadoPagada = "PAGADA";
        private const string CondicionSinAnticipo = "3";

        internal static int ObtenerCoordinadorComercial(Datos.DB_9AE444_facturacionAvEntities db)
        {
            return ObtenerCoordinadoresComerciales(db).FirstOrDefault();
        }

        private static List<int> ObtenerCoordinadoresComerciales(Datos.DB_9AE444_facturacionAvEntities db)
        {
            return db.Usuario.Where(a => a.usu_estado == "A" && a.tipoUsuario == 2)
                .OrderBy(a => a.usu_secuencial)
                .Select(a => a.usu_secuencial)
                .ToList();
        }

        internal static bool PuedeResolverExcepcionSinAnticipo(int usuarioId, int tipoUsuario)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                // El coordinador comercial (perfil 2) resuelve normalmente.
                // El administrador (perfil 1) conserva acceso global para soporte y supervisión.
                return (tipoUsuario == 1 || tipoUsuario == 2)
                    && db.Usuario.Any(a => a.usu_secuencial == usuarioId
                        && (a.tipoUsuario == 1 || a.tipoUsuario == 2)
                        && a.usu_estado == "A");
            }
        }

        internal static void PrepararVentaNueva(int idVenta, int idEmisor)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (venta == null || EsCotizacion(venta))
                    return;

                bool requiereAprobacionCoordinador = EsCondicionSinAnticipo(venta);
                if (requiereAprobacionCoordinador)
                {
                    venta.anticipo = 0m;
                    venta.estado = "COORDINADORC";
                    venta.estadoAprobado = EstadoIncompleta;
                    venta.aprobacion = "PENDIENTE COORDINADOR COMERCIAL";
                    string cliente = db.CLIENTES.Where(a => a.codCliente == venta.idCliente)
                        .Select(a => a.nombreRazonSocial).FirstOrDefault() ?? "Cliente";
                    CrearNotificaciones(db, venta.sec, idEmisor, ObtenerCoordinadoresComerciales(db),
                        "Venta sin anticipo pendiente de aprobación, cliente: " + cliente,
                        "VENTAS", null, null);
                    db.SaveChanges();
                    return;
                }

                venta.aprobacion = "NO REQUIERE APROBACION";
                db.SaveChanges();
            }

            if (GestionTributaria.FacturacionElectronicaFlujoService.EsVenta(idVenta)
                || GestionTributaria.RepositorioTramitesService.EsVentaDeTramite(idVenta))
            {
                EnrutarVentaSiLista(idVenta, idEmisor);
                return;
            }

            NotificacionesAutomaticasService.NotificarAnalisis(idVenta, idEmisor,
                NotificacionesAutomaticasService.VentaRegistrada,
                "Venta registrada por Comercial.");
            EnrutarVentaSiLista(idVenta, idEmisor);
        }

        internal static bool EnrutarVentaSiLista(int idVenta, int idEmisor)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (venta == null || EsCotizacion(venta) || string.Equals(venta.estado, "ELIMINADO", StringComparison.OrdinalIgnoreCase))
                    return false;

                bool sinAnticipo = venta.anticipo.GetValueOrDefault() <= 0m;
                bool requiereAprobacionCoordinador = EsCondicionSinAnticipo(venta);
                if (requiereAprobacionCoordinador && !Normalizar(venta.aprobacion).StartsWith("AUTORIZADO"))
                    return false;

                bool yaEnAnalisis = string.Equals(venta.estado, "PROCESADO", StringComparison.OrdinalIgnoreCase)
                    && (venta.estadoProceso == 2 || venta.estadoProceso == 6);

                Datos.GTSERVICIOS servicio = db.GTSERVICIOS.FirstOrDefault(a => a.idServicio == venta.idServicio);
                bool requiereContrato = servicio != null
                    && ContratoServicios.RequiereContrato(servicio.descripcion)
                    && !ContratoServicios.EstaTemporalmenteDesactivado(venta.lineaServicio, servicio.descripcion);
                if (requiereContrato && !ContratoServicioStore.Obtener(idVenta).Firmado)
                {
                    venta.estado = "CONTRATO_PENDIENTE";
                    venta.estadoAprobado = EstadoIncompleta;
                    db.SaveChanges();
                    return false;
                }

                if (GestionTributaria.FacturacionElectronicaFlujoService.EsServicio(
                    servicio == null ? string.Empty : servicio.descripcion))
                    return GestionTributaria.FacturacionElectronicaFlujoService.EnviarVenta(idVenta, idEmisor);

                if (GestionTributaria.RepositorioTramitesService.EsServicioDeTramite(servicio == null ? string.Empty : servicio.descripcion))
                    return GestionTributaria.RepositorioTramitesService.EnviarVentaAlRepositorio(idVenta, idEmisor);

                venta.estado = "PROCESADO";
                venta.estadoAprobado = EstadoPendiente;
                venta.estadoProceso = 2;
                if (!sinAnticipo)
                    venta.aprobacion = "NO REQUIERE APROBACION";
                db.SaveChanges();

                if (!yaEnAnalisis)
                {
                    string cliente = db.CLIENTES.Where(a => a.codCliente == venta.idCliente)
                        .Select(a => a.nombreRazonSocial).FirstOrDefault() ?? "Cliente";
                    CrearNotificaciones(db, venta.sec, idEmisor,
                        db.Usuario.Where(a => (a.tipoUsuario == 4 || a.tipoUsuario == 10) && a.usu_estado == "A")
                            .Select(a => a.usu_secuencial).ToList(),
                        "Venta registrada por Comercial y disponible en Análisis, cliente: " + cliente, "VENTAS",
                        NotificacionesAutomaticasService.VentaRegistrada,
                        "Venta registrada por Comercial.");
                }
                db.SaveChanges();
                return true;
            }
        }

        internal static bool ResolverVentaSinAnticipo(int idVenta, bool aprobar, string observacion, int usuarioId, int tipoUsuario)
        {
            if (!PuedeResolverExcepcionSinAnticipo(usuarioId, tipoUsuario))
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                bool pendienteCoordinador = venta != null
                    && (string.Equals(venta.estado, "COORDINADORC", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(venta.estado, "COORDINADOR_RECHAZADO", StringComparison.OrdinalIgnoreCase));
                if (venta == null || !pendienteCoordinador || !EsCondicionSinAnticipo(venta) || EsCotizacion(venta))
                    return false;

                venta.observacionCoordinador = (observacion ?? string.Empty).Trim();
                venta.aprobacion = aprobar ? "AUTORIZADO SIN ANTICIPO" : "RECHAZADO SIN ANTICIPO";
                venta.estadoAprobado = aprobar ? EstadoIncompleta : EstadoIncompleta;
                venta.estado = aprobar ? "COORDINADORC" : "COORDINADOR_RECHAZADO";

                foreach (Datos.GTFLUJOESTADO aviso in db.GTFLUJOESTADO.Where(a => a.idServicioFlujo == idVenta && a.origen == "VENTAS"))
                {
                    aviso.estado = "PROCESADO";
                    aviso.atendido = true;
                    aviso.respuestaLeido = true;
                    aviso.fechaReceptor = DateTime.Now;
                    aviso.mensajeReceptor = aprobar ? "Venta sin anticipo autorizada" : "Venta sin anticipo rechazada";
                }
                db.SaveChanges();
            }

            if (aprobar)
                EnrutarVentaSiLista(idVenta, usuarioId);
            return true;
        }

        internal static bool DevolverVenta(int idVenta, string destino, string observacion, int emisorId)
        {
            if (string.IsNullOrWhiteSpace(observacion))
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (venta == null || EsCotizacion(venta) || venta.estadoProceso == 1
                    || venta.estadoProceso == 3 || venta.estadoProceso == 7)
                    return false;

                bool comercial = string.Equals(destino, "COMERCIAL", StringComparison.OrdinalIgnoreCase);
                venta.estadoProceso = comercial ? 7 : 3;
                venta.asignacionUsuario = null;
                venta.observacionAnalisis = observacion.Trim();
                venta.fechaObsAnalisis = DateTime.Now;
                List<int> receptores = comercial
                    ? ObtenerReceptoresComerciales(db, venta)
                    : ObtenerReceptoresServicioCliente(db, venta);
                if (receptores.Count == 0)
                    return false;
                CrearNotificaciones(db, idVenta, emisorId, receptores,
                    (comercial ? "Devuelto a Comercial: " : "Devuelto a Servicio al Cliente: ") + observacion.Trim(), "FLUJO",
                    comercial ? NotificacionesAutomaticasService.DevueltaComercial : NotificacionesAutomaticasService.DevueltaServicioCliente,
                    comercial ? "Análisis devolvió la gestión a Comercial: " + observacion.Trim()
                        : "Análisis devolvió la gestión a Servicio al Cliente: " + observacion.Trim());
                db.SaveChanges();
                Cliente360ActividadService.RegistrarVenta(idVenta, emisorId,
                    comercial ? "Servicio devuelto por Análisis a Comercial para revisión" : "Servicio devuelto por Análisis a Servicio al Cliente para revisión");
                return true;
            }
        }

        internal static bool RetornarAAnalisis(int idVenta, string respuesta, int emisorId)
        {
            if (string.IsNullOrWhiteSpace(respuesta))
                return false;

            if (GestionTributaria.FacturacionElectronicaFlujoService.EsVenta(idVenta))
                return GestionTributaria.FacturacionElectronicaFlujoService.RetornarDesdeComercial(idVenta, respuesta, emisorId);

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (venta == null || (venta.estadoProceso != 7 && venta.estadoProceso != 3))
                    return false;

                Datos.Usuario usuario = db.Usuario.FirstOrDefault(a => a.usu_secuencial == emisorId && a.usu_estado == "A");
                bool perfilGlobal = usuario != null && (usuario.tipoUsuario == 1 || usuario.tipoUsuario == 7 || usuario.tipoUsuario == 13);
                bool usuarioAsignado = db.GTFLUJOESTADO.Any(a => a.idServicioFlujo == idVenta
                    && a.origen == "FLUJO"
                    && a.idReceptor == emisorId
                    && a.estado == "PENDIENTE"
                    && a.atendido != true
                    && a.mensajeEmisor.StartsWith("Devuelto a "));
                if (!perfilGlobal && !usuarioAsignado)
                    return false;

                List<Datos.GTFLUJOESTADO> solicitudesPendientes = db.GTFLUJOESTADO
                    .Where(a => a.idServicioFlujo == idVenta
                        && a.origen == "FLUJO"
                        && a.estado == "PENDIENTE"
                        && a.atendido != true
                        && a.mensajeEmisor.StartsWith("Devuelto a "))
                    .ToList();

                venta.estadoProceso = 6;
                venta.asignacionUsuario = null;
                venta.observacionAnalisis = respuesta.Trim();
                venta.fechaObsAnalisis = DateTime.Now;
                foreach (Datos.GTFLUJOESTADO solicitud in solicitudesPendientes)
                {
                    solicitud.estado = "PROCESADO";
                    solicitud.atendido = true;
                    solicitud.respuestaLeido = false;
                    solicitud.fechaReceptor = DateTime.Now;
                    solicitud.mensajeReceptor = respuesta.Trim();
                }
                List<int> receptores = db.Usuario.Where(a => (a.tipoUsuario == 4 || a.tipoUsuario == 10) && a.usu_estado == "A")
                    .Select(a => a.usu_secuencial).ToList();
                CrearNotificaciones(db, idVenta, emisorId, receptores,
                    "Gestión completada y devuelta a Análisis: " + respuesta.Trim(), "FLUJO",
                    NotificacionesAutomaticasService.RetornadaAnalisis,
                    "La gestión fue completada y retornada a Análisis: " + respuesta.Trim(), false);
                db.SaveChanges();
                Cliente360ActividadService.RegistrarVenta(idVenta, emisorId, "Servicio retornado a Análisis");
                return true;
            }
        }

        public static bool FinalizarVenta(int idVenta, int emisorId)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (venta == null || EsCotizacion(venta))
                    return false;

                venta.estadoProceso = 1;
                venta.asignacionUsuario = null;
                db.SaveChanges();

                try
                {
                    db.Database.ExecuteSqlCommand(@"
                        UPDATE GTCLIENTESSERVICIOS
                           SET FechaFinalizacionAnalisis = COALESCE(FechaFinalizacionAnalisis, GETDATE()),
                               FechaLimiteCobroComercial = COALESCE(FechaLimiteCobroComercial, DATEADD(DAY, 10, GETDATE()))
                         WHERE sec = @id", new SqlParameter("@id", idVenta));

                    List<int> comerciales = ObtenerReceptoresComerciales(db, venta);
                    CrearNotificaciones(db, idVenta, emisorId, comerciales,
                        "Servicio finalizado por Análisis. Comercial dispone de 10 días para cobrar el saldo pendiente.", "FLUJO",
                        NotificacionesAutomaticasService.FinalizadaCobroComercial,
                        "Análisis finalizó el servicio. Comercial dispone de 10 días para cobrar el saldo pendiente.");
                    db.SaveChanges();
                    Cliente360ActividadService.RegistrarVenta(idVenta, emisorId, "Servicio finalizado por Análisis");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("FinalizarVenta avisos: " + ex.Message);
                }
            }
            try
            {
                ActualizarEstadoPago(idVenta);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("ActualizarEstadoPago: " + ex.Message);
            }
            return true;
        }

        internal static void ActualizarEstadoPago(int idVenta)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                db.Database.ExecuteSqlCommand(@"
                    ;WITH Pagos AS
                    (
                        SELECT s.sec,
                               ISNULL((SELECT SUM(p.pago) FROM GTPAGOSERVICIOS p
                                       WHERE p.idServicio = s.sec AND ISNULL(p.estado, '') <> 'ELIMINADO'), 0)
                             + ISNULL((SELECT SUM(cp.MontoPagado)
                                       FROM CobranzaDocumento d
                                       INNER JOIN CobranzaPago cp ON cp.IdDocumentoCartera = d.IdDocumentoCartera
                                       WHERE d.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                                         AND d.IdOrigen = s.sec
                                         AND ISNULL(cp.Estado, 'REGISTRADO') NOT IN ('ANULADO','ELIMINADO')), 0) AS Pagado,
                               ISNULL(s.total, 0) - ISNULL(s.anticipo, 0) AS SaldoBase
                        FROM GTCLIENTESSERVICIOS s WHERE s.sec = @id
                    )
                    UPDATE s
                       SET EstadoPago = CASE WHEN p.SaldoBase - p.Pagado <= 0 THEN 'PAGADA' ELSE 'PENDIENTE' END,
                           estadoAprobado = CASE
                               WHEN p.SaldoBase - p.Pagado <= 0 THEN 'PAGADA'
                               WHEN UPPER(LTRIM(RTRIM(ISNULL(s.estadoAprobado, '')))) = 'PAGADA' THEN 'PENDIENTE'
                               ELSE s.estadoAprobado END,
                           FechaPagoTotal = CASE
                               WHEN p.SaldoBase - p.Pagado <= 0 THEN COALESCE(s.FechaPagoTotal, GETDATE())
                               ELSE NULL END
                    FROM GTCLIENTESSERVICIOS s
                    INNER JOIN Pagos p ON p.sec = s.sec;", new SqlParameter("@id", idVenta));
            }
        }

        internal static List<int> ObtenerReceptoresComerciales(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS venta)
        {
            HashSet<int> ids = new HashSet<int>();
            if (venta.idUser.GetValueOrDefault() > 0)
                ids.Add(venta.idUser.Value);
            if (venta.idVendedor1.GetValueOrDefault() > 0)
            {
                int vendedor = venta.idVendedor1.Value;
                int usuarioVendedor = db.VENDEDOR.Where(a => a.sec == vendedor || a.idUsuario == vendedor)
                    .Select(a => a.idUsuario).FirstOrDefault().GetValueOrDefault();
                ids.Add(usuarioVendedor > 0 ? usuarioVendedor : vendedor);
            }
            return db.Usuario.Where(a => ids.Contains(a.usu_secuencial) && a.usu_estado == "A")
                .Select(a => a.usu_secuencial).Distinct().ToList();
        }

        private static List<int> ObtenerReceptoresServicioCliente(Datos.DB_9AE444_facturacionAvEntities db, Datos.GTCLIENTESSERVICIOS venta)
        {
            int ejecutivo = db.CLIENTES.Where(a => a.codCliente == venta.idCliente)
                .Select(a => a.idEjecutivoCuenta).FirstOrDefault().GetValueOrDefault();
            if (ejecutivo > 0)
                return new List<int> { ejecutivo };
            return db.Usuario.Where(a => (a.tipoUsuario == 5 || a.tipoUsuario == 8) && a.usu_estado == "A")
                .Select(a => a.usu_secuencial).ToList();
        }

        internal static void CrearNotificaciones(Datos.DB_9AE444_facturacionAvEntities db, int idVenta, int emisorId,
            IEnumerable<int> receptores, string mensaje, string origen, string eventoAutomatico,
            string mensajeAutomatico, bool unica = true)
        {
            List<int> destinatarios = receptores.Where(a => a > 0).Distinct().ToList();
            bool esDevolucion = mensaje.StartsWith("Devuelto a ", StringComparison.OrdinalIgnoreCase);
            foreach (int receptor in destinatarios)
            {
                bool pendienteExistente = db.GTFLUJOESTADO.Any(a => a.idServicioFlujo == idVenta
                    && a.idReceptor == receptor && a.origen == origen && a.estado == "PENDIENTE"
                    && a.atendido != true);
                if (pendienteExistente && !esDevolucion)
                    continue;

                db.GTFLUJOESTADO.Add(new Datos.GTFLUJOESTADO
                {
                    idServicioFlujo = idVenta,
                    idEmisor = emisorId,
                    idReceptor = receptor,
                    fechaEmisor = DateTime.Now,
                    mensajeEmisor = mensaje,
                    estado = "PENDIENTE",
                    origen = origen,
                    idEstadoProceso = 0,
                    respuestaLeido = false,
                    EmisorLeido = false,
                    atendido = false
                });
            }

            if (!string.IsNullOrWhiteSpace(eventoAutomatico) && !string.IsNullOrWhiteSpace(mensajeAutomatico))
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (venta != null)
                    NotificacionesAutomaticasService.RegistrarConFlujo(db, venta, emisorId, destinatarios,
                        eventoAutomatico, mensajeAutomatico, unica);
            }
        }

        private static bool EsCotizacion(Datos.GTCLIENTESSERVICIOS venta)
        {
            return string.Equals((venta.estado ?? string.Empty).Trim(), "COTIZACION", StringComparison.OrdinalIgnoreCase);
        }

        private static bool EsCondicionSinAnticipo(Datos.GTCLIENTESSERVICIOS venta)
        {
            return string.Equals((venta.condicionesPago ?? string.Empty).Trim(), CondicionSinAnticipo, StringComparison.Ordinal);
        }

        private static string Normalizar(string valor)
        {
            return (valor ?? string.Empty).Trim().ToUpperInvariant();
        }
    }
}
