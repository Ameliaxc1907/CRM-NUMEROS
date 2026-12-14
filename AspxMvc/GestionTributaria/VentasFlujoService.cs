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
        internal const string EstadoPendienteDeBorrador = "PENDIENTE_BORRADOR";
        private const string CondicionSinAnticipo = "3";

        internal static void IniciarBorradorDeclaracion(Datos.DB_9AE444_facturacionAvEntities db, int ventaId, string servicio)
        {
            string categoria = GestionTributaria.RenovacionesReglas.Categoria(servicio);
            if (categoria != "IVA" && categoria != "RENTA")
                return;

            db.Database.ExecuteSqlCommand(@"UPDATE dbo.GTCLIENTESSERVICIOS
                SET EstadoBorradorDeclaracion = @estado
                WHERE sec = @venta AND EstadoBorradorDeclaracion IS NULL AND ISNULL(EsVentaDevoluciones, 0) = 0
                    AND estado IN ('PROCESADO', 'COORDINADORC')",
                new SqlParameter("@venta", ventaId), new SqlParameter("@estado", EstadoPendienteDeBorrador));
        }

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
            PrepararVentaNueva(idVenta, idEmisor, null);
        }

        internal static void PrepararVentaNueva(int idVenta, int idEmisor, string estadoOrdenDevolucion)
        {
            PrepararVentaNueva(idVenta, idEmisor, estadoOrdenDevolucion, null, null);
        }

        internal static void PrepararVentaDevolucionEnTransaccion(SqlConnection conexion, SqlTransaction transaccion,
            Datos.GTCLIENTESSERVICIOS venta, int idEmisor, string estadoOrdenDevolucion,
            decimal? valorSaldoFavorEstimado, int? ordenOrigenId = null)
        {
            if (venta == null || EsCotizacion(venta))
                return;
            string estadoFinalDevolucion = string.IsNullOrWhiteSpace(estadoOrdenDevolucion)
                ? GestionTributaria.OrdenesDevolucionesService.EstadoProcesar
                : estadoOrdenDevolucion;

            if (EsCondicionSinAnticipo(venta))
            {
                venta.anticipo = 0m;
                venta.estado = "COORDINADORC";
                venta.estadoAprobado = EstadoIncompleta;
                venta.aprobacion = "PENDIENTE COORDINADOR COMERCIAL";
            }

            GestionTributaria.OrdenesDevolucionesService.CrearOrdenDesdeVentaRegistrada(
                conexion, transaccion, venta.sec, idEmisor, estadoFinalDevolucion, valorSaldoFavorEstimado, ordenOrigenId);
        }

        internal static void RegistrarHistorialSinAnticipo(int ventaId, int usuarioId, string estadoAnterior)
        {
            GestionTributaria.VentaHistorialService.Registrar(ventaId, usuarioId, estadoAnterior, "COORDINADORC",
                "Sin anticipo: requiere aprobación coordinador comercial", "COMERCIAL");
        }

        internal static void PrepararVentaNueva(int idVenta, int idEmisor, string estadoOrdenDevolucion,
            decimal? valorSaldoFavorEstimado, int? ordenOrigenId = null)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (venta == null || EsCotizacion(venta))
                    return;
                bool esDevolucion = GestionTributaria.VentaRevisionService.Obtener(idVenta).EsVentaDevoluciones
                    || (venta.idServicio.HasValue && GestionTributaria.OrdenesDevolucionesService.EsServicioDevolucionId(venta.idServicio.Value));
                string estadoFinalDevolucion = string.IsNullOrWhiteSpace(estadoOrdenDevolucion)
                    ? GestionTributaria.OrdenesDevolucionesService.EstadoProcesar
                    : estadoOrdenDevolucion;
                bool requiereAprobacionCoordinador = EsCondicionSinAnticipo(venta);
                if (requiereAprobacionCoordinador)
                {
                    string estadoAnterior = venta.estado;
                    venta.anticipo = 0m;
                    venta.estado = "COORDINADORC";
                    venta.estadoAprobado = EstadoIncompleta;
                    venta.aprobacion = "PENDIENTE COORDINADOR COMERCIAL";
                    string cliente = db.CLIENTES.Where(a => a.codCliente == venta.idCliente)
                        .Select(a => a.nombreRazonSocial).FirstOrDefault() ?? "Cliente";
                    CrearNotificaciones(db, venta.sec, idEmisor, ObtenerCoordinadoresComerciales(db),
                        "Venta sin anticipo pendiente de aprobaciÃ³n, cliente: " + cliente,
                        "VENTAS", null, null);
                    db.SaveChanges();
                    RegistrarHistorialSinAnticipo(idVenta, idEmisor, estadoAnterior);
                    if (esDevolucion)
                        GestionTributaria.OrdenesDevolucionesService.CrearOrdenDesdeVentaRegistrada(
                            idVenta, idEmisor, estadoFinalDevolucion, valorSaldoFavorEstimado, ordenOrigenId);
                    return;
                }

                if (esDevolucion)
                {
                    GestionTributaria.OrdenesDevolucionesService.CrearOrdenDesdeVentaRegistrada(
                        idVenta, idEmisor, estadoFinalDevolucion, valorSaldoFavorEstimado, ordenOrigenId);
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

                if (GestionTributaria.VentaRevisionService.Obtener(idVenta).EsVentaDevoluciones)
                    return GestionTributaria.OrdenesDevolucionesService.CrearOrdenDesdeVentaRegistrada(idVenta, idEmisor);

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

        internal static bool AsignarVentaAnalisis(int ventaId, int analistaId, int coordinadorId)
        {
            if (ventaId <= 0 || analistaId < 0 || coordinadorId <= 0)
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return db.Database.ExecuteSqlCommand(@"
                    UPDATE GTCLIENTESSERVICIOS WITH (UPDLOCK, ROWLOCK)
                       SET asignacionUsuario = NULLIF(@analista, 0)
                     WHERE sec = @venta AND estadoProceso IN (2, 6)
                       AND EXISTS (SELECT 1 FROM Usuario WHERE usu_secuencial = @coordinador
                                   AND usu_estado = 'A' AND tipoUsuario IN (1, 4))
                       AND (@analista = 0 OR EXISTS (SELECT 1 FROM Usuario WHERE usu_secuencial = @analista
                                                    AND usu_estado = 'A' AND (tipoUsuario IN (4, 10)
                                                        OR EXISTS(SELECT 1 FROM Usuario A WHERE A.usu_secuencial=@coordinador
                                                            AND A.usu_estado='A' AND A.tipoUsuario=1))))",
                    new SqlParameter("@venta", ventaId), new SqlParameter("@analista", analistaId),
                    new SqlParameter("@coordinador", coordinadorId)) == 1;
            }
        }

        internal static bool DevolverVenta(int idVenta, string destino, string observacion, int emisorId, int receptorComercial = 0)
        {
            return DevolverVenta(idVenta, destino, observacion, emisorId, receptorComercial, null);
        }

        internal static bool DevolverVenta(int idVenta, string destino, string observacion, int emisorId, int receptorComercial,
            Action<Datos.DB_9AE444_facturacionAvEntities, Datos.GTCLIENTESSERVICIOS> guardarGestion)
        {
            return TransferirVenta(idVenta, destino, observacion, emisorId, receptorComercial, guardarGestion, false);
        }

        internal static bool RetornarAlOrigen(int idVenta, string respuesta, int emisorId)
        {
            return TransferirVenta(idVenta, null, respuesta, emisorId, 0, null, true);
        }

        private static bool TransferirVenta(int idVenta, string destino, string observacion, int emisorId, int receptorComercial,
            Action<Datos.DB_9AE444_facturacionAvEntities, Datos.GTCLIENTESSERVICIOS> guardarGestion, bool retornarAlOrigen)
        {
            if (string.IsNullOrWhiteSpace(observacion))
                return false;

            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = db.Database.BeginTransaction())
            {
                // Bloquear venta y luego orden, igual que al crearla, evita un traslado concurrente sin gestión.
                if (guardarGestion == null && db.Database.SqlQuery<int>(@"DECLARE @ventaBloqueada int;
                    SELECT @ventaBloqueada=sec FROM dbo.GTCLIENTESSERVICIOS WITH(UPDLOCK,HOLDLOCK) WHERE sec=@venta;
                    IF OBJECT_ID('dbo.GTORDENESDEVOLUCIONES','U') IS NULL SELECT 0;
                    ELSE SELECT COUNT(*) FROM dbo.GTORDENESDEVOLUCIONES WITH(UPDLOCK,HOLDLOCK) WHERE VentaId=@venta",
                    new SqlParameter("@venta", idVenta)).Single() > 0)
                    throw new InvalidOperationException("Continúe esta orden desde Gestionar en su bandeja de devoluciones para conservar sus etapas, controles e historial.");
                Datos.GTCLIENTESSERVICIOS venta = GestionTributaria.HistorialDevueltasService.CargarVenta(db, idVenta);
                Datos.Usuario emisor = db.Usuario.FirstOrDefault(a => a.usu_secuencial == emisorId && a.usu_estado == "A");
                if (venta == null || emisor == null || EsCotizacion(venta) || venta.estadoProceso == 1)
                    return false;

                var devolucion = GestionTributaria.HistorialDevueltasService.UltimaDevolucion(db, idVenta);
                int estadoActual = venta.estadoProceso.GetValueOrDefault();
                string areaActual = GestionTributaria.HistorialDevueltasService.AreaEstado(estadoActual);
                string origen = devolucion == null ? string.Empty : GestionTributaria.HistorialDevueltasService.NombreDepartamento(devolucion.AreaOrigen);
                if (retornarAlOrigen && (origen.Length == 0
                    || GestionTributaria.HistorialDevueltasService.NombreDepartamento(devolucion.AreaDestino) != areaActual)) return false;
                string destinoNormalizado = retornarAlOrigen
                    ? origen == "Servicio al Cliente" ? "SERVICIO_CLIENTE" : origen == "Análisis" ? "ANALISIS" : Normalizar(origen)
                    : Normalizar(destino);
                string descripcionServicio = db.GTSERVICIOS.Where(a => a.idServicio == venta.idServicio)
                    .Select(a => a.descripcion).FirstOrDefault();
                bool esVentaElectronica = GestionTributaria.FacturacionElectronicaFlujoService.EsServicio(descripcionServicio);
                int estadoDestino = destinoNormalizado == "COMERCIAL" ? 7
                    : destinoNormalizado == "SERVICIO_CLIENTE" ? (esVentaElectronica ? 10 : 3)
                    : destinoNormalizado == "COBRANZA" ? 11
                    : destinoNormalizado == "ANALISIS" ? 6 : 0;
                string areaDestino = GestionTributaria.HistorialDevueltasService.AreaEstado(estadoDestino);
                if (estadoDestino == 0 || (guardarGestion == null && areaActual == areaDestino)
                    || !PuedeTransferirGestion(db, venta, emisor, esVentaElectronica))
                    return false;

                bool esRetorno = devolucion != null && areaDestino == origen
                    && GestionTributaria.HistorialDevueltasService.NombreDepartamento(devolucion.AreaDestino) == areaActual;
                bool esRetornoElectronico = esVentaElectronica && estadoDestino == 10 && esRetorno;
                int? responsableRetorno = null;
                if (esRetorno && (estadoDestino == 6 || estadoDestino == 3 || estadoDestino == 10))
                    responsableRetorno = db.Usuario.Where(u => u.usu_secuencial == devolucion.UsuarioId && u.usu_estado == "A"
                        && (estadoDestino == 6 ? u.tipoUsuario == 4 || u.tipoUsuario == 10
                            : u.tipoUsuario == 5 || u.tipoUsuario == 8))
                        .Select(u => (int?)u.usu_secuencial).FirstOrDefault();
                int responsableId = responsableRetorno.GetValueOrDefault();

                List<int> receptores;
                string nombreDestino;
                string evento;
                if (estadoDestino == 7)
                {
                    nombreDestino = "Comercial";
                    evento = NotificacionesAutomaticasService.DevueltaComercial;
                    if (receptorComercial > 0)
                    {
                        if (!db.Usuario.Any(a => a.usu_secuencial == receptorComercial && a.usu_estado == "A"
                            && (emisor.tipoUsuario == 1 || a.tipoUsuario == 2 || a.tipoUsuario == 3)))
                            return false;
                        receptores = new List<int> { receptorComercial };
                    }
                    else
                    {
                        receptores = db.Usuario.Where(a => a.usu_estado == "A" && (a.tipoUsuario == 2 || a.tipoUsuario == 3))
                            .Select(a => a.usu_secuencial).ToList();
                    }
                }
                else if (estadoDestino == 3 || estadoDestino == 10)
                {
                    nombreDestino = "Servicio al Cliente";
                    evento = NotificacionesAutomaticasService.DevueltaServicioCliente;
                    receptores = responsableId > 0
                        ? new List<int> { responsableId } : ObtenerReceptoresServicioCliente(db, venta);
                }
                else if (estadoDestino == 11)
                {
                    nombreDestino = "Cobranza";
                    evento = NotificacionesAutomaticasService.DevueltaCobranza;
                    receptores = db.Usuario.Where(a => a.usu_estado == "A" && a.tipoUsuario == 14)
                        .Select(a => a.usu_secuencial).ToList();
                }
                else
                {
                    nombreDestino = "Análisis";
                    evento = NotificacionesAutomaticasService.RetornadaAnalisis;
                    if (venta.asignacionUsuario.HasValue && venta.asignacionUsuario.Value > 0)
                        receptores = new List<int> { venta.asignacionUsuario.Value };
                    else
                        receptores = db.Usuario.Where(a => a.usu_estado == "A" && (a.tipoUsuario == 4 || a.tipoUsuario == 10))
                        .Select(a => a.usu_secuencial).ToList();
                }

                if (receptores.Count == 0 && emisorId > 0) receptores = new List<int> { emisorId };
                if (receptores.Count == 0)
                    return false;

                int estadoOrigenHistorial = venta.estadoProceso.GetValueOrDefault();
                string mensajeDevolucion = GestionTributaria.HistorialDevueltasService.FormatearMensaje(
                    estadoOrigenHistorial, emisor.usu_nombre, observacion);
                if (guardarGestion != null) guardarGestion(db, venta);

                List<Datos.GTFLUJOESTADO> pendientesActuales = db.GTFLUJOESTADO
                    .Where(a => a.idServicioFlujo == idVenta && a.origen == "FLUJO"
                        && a.estado == "PENDIENTE" && a.atendido != true)
                    .ToList();
                foreach (Datos.GTFLUJOESTADO pendiente in pendientesActuales)
                {
                    pendiente.estado = "PROCESADO";
                    pendiente.atendido = true;
                    pendiente.respuestaLeido = false;
                    pendiente.fechaReceptor = DateTime.Now;
                    pendiente.mensajeReceptor = mensajeDevolucion;
                }

                venta.estadoProceso = estadoDestino;
                venta.asignacionUsuario = estadoDestino == 6 && guardarGestion != null
                    ? venta.asignacionUsuario : responsableId > 0 ? (int?)responsableId : null;
                venta.observacionAnalisis = observacion.Trim();
                venta.fechaObsAnalisis = DateTime.Now;
                if (esVentaElectronica)
                {
                    db.Database.ExecuteSqlCommand(@"
                        UPDATE dbo.FacturacionElectronicaGestion
                           SET Estado = @estadoGestion, Observacion = @observacion, FechaActualizacion = GETDATE(),
                               ResponsableId = CASE WHEN @destino=10 THEN @responsable ELSE ResponsableId END
                         WHERE VentaId = @venta;
                        INSERT INTO dbo.FacturacionElectronicaGestionHistorial (VentaId, Evento, Detalle, UsuarioId)
                        VALUES (@venta, @eventoHistorial, @observacion, @usuario);",
                        new SqlParameter("@estadoGestion", estadoDestino == 10 ? (responsableId > 0 ? "EN_GESTION" : "PENDIENTE") : "DEVUELTA"),
                        new SqlParameter("@observacion", observacion.Trim()),
                        new SqlParameter("@destino", estadoDestino),
                        new SqlParameter("@responsable", (object)responsableRetorno ?? DBNull.Value),
                        new SqlParameter("@venta", idVenta),
                        new SqlParameter("@eventoHistorial", esRetornoElectronico ? "RETORNADA_EFACT" : "ENVIADA_" + destinoNormalizado),
                        new SqlParameter("@usuario", emisorId));
                }
                if (esRetornoElectronico)
                    NotificacionesAutomaticasService.RegistrarConFlujo(db, venta, emisorId, receptores,
                        NotificacionesAutomaticasService.VentaFacturacionElectronica,
                        "La gestión fue atendida y retornada a Servicio al Cliente: " + mensajeDevolucion, false, true, true);
                else
                    CrearNotificaciones(db, idVenta, emisorId, receptores,
                        "Devuelto a " + nombreDestino + ": " + mensajeDevolucion, "FLUJO", evento,
                        mensajeDevolucion, false);
                GestionTributaria.HistorialDevueltasService.Registrar(db, idVenta, estadoOrigenHistorial, estadoDestino,
                    esRetorno ? "RETORNO" : "DEVOLUCION", observacion, emisorId);
                db.SaveChanges();
                transaccion.Commit();
                Cliente360ActividadService.RegistrarVenta(idVenta, emisorId, "Servicio enviado a " + nombreDestino + " para gestión");
                return true;
            }
        }

        private static bool PuedeTransferirGestion(Datos.DB_9AE444_facturacionAvEntities db,
            Datos.GTCLIENTESSERVICIOS venta, Datos.Usuario emisor, bool esVentaElectronica)
        {
            int perfil = emisor.tipoUsuario.GetValueOrDefault();
            int estado = venta.estadoProceso.GetValueOrDefault();
            if (perfil == 1 || perfil == 7 || perfil == 13)
                return estado == 2 || estado == 3 || estado == 6 || estado == 7 || estado == 10 || estado == 11;
            if (perfil == 10 && (estado == 2 || estado == 6))
                return true;
            if (perfil == 4 && (estado == 2 || estado == 6))
                return true;

            if ((estado == 3 || (esVentaElectronica && estado == 10)) && (perfil == 5 || perfil == 8))
                return true;

            bool perfilDelArea = (estado == 7 && (perfil == 2 || perfil == 3))
                || (estado == 3 && (perfil == 5 || perfil == 8))
                || (estado == 11 && perfil == 14);
            return perfilDelArea && db.GTFLUJOESTADO.Any(a => a.idServicioFlujo == venta.sec
                && a.origen == "FLUJO" && a.idReceptor == emisor.usu_secuencial
                && a.estado == "PENDIENTE" && a.atendido != true);
        }

        internal static bool RetornarAAnalisis(int idVenta, string respuesta, int emisorId)
        {
            return RetornarAlOrigen(idVenta, respuesta, emisorId);
        }

        internal static bool GestionarServicioCliente(int ventaId, int usuarioId, string estado)
        {
            if (estado != "3" && estado != "3-GESTION" && estado != "1") return false;
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var transaccion = db.Database.BeginTransaction())
            {
                var venta = db.GTCLIENTESSERVICIOS.SqlQuery(@"SELECT V.* FROM GTCLIENTESSERVICIOS V WITH (UPDLOCK,HOLDLOCK)
                    INNER JOIN GTSERVICIOS S ON S.idServicio=V.idServicio
                    WHERE V.sec=@venta AND ISNULL(V.estadoEliminado,'NO')<>'SI'
                        AND UPPER(ISNULL(V.estado,'')) NOT IN ('ELIMINADO','COTIZACION')
                        AND S.descripcion COLLATE Latin1_General_CI_AI NOT IN ('FACTURACION ELECTRONICA','PAQUETE DE FACTURACION','FIRMA ELECTRONICA')
                        AND (V.estadoProceso=3 OR (V.estadoProceso=1 AND EXISTS(SELECT 1 FROM VentasDevueltasHistorial H
                            WHERE H.VentaId=V.sec AND H.Id=(SELECT MAX(H2.Id) FROM VentasDevueltasHistorial H2 WHERE H2.VentaId=V.sec)
                            AND H.Movimiento='FINALIZAR' AND H.AreaOrigen=N'Servicio al Cliente')))
                        AND EXISTS(SELECT 1 FROM Usuario U WHERE U.usu_secuencial=@usuario AND U.usu_estado='A'
                            AND U.tipoUsuario IN (1,5,7,8,13))", new SqlParameter("@venta", ventaId),
                    new SqlParameter("@usuario", usuarioId)).FirstOrDefault();
                if (venta == null) return false;
                int anterior = venta.estadoProceso.GetValueOrDefault();
                bool esVentaDevoluciones = GestionTributaria.VentaRevisionService.Obtener(ventaId).EsVentaDevoluciones
                    || GestionTributaria.OrdenesDevolucionesService.ServiciosDevolucionIds.Contains(venta.idServicio.GetValueOrDefault())
                    || db.Database.SqlQuery<int>("SELECT COUNT(*) FROM dbo.GTORDENESDEVOLUCIONES WHERE VentaId=@venta",
                        new SqlParameter("@venta", ventaId)).Single() > 0;

                if (estado == "1")
                {
                    if (GestionTributaria.OrdenesDevolucionesGestionService.EsGestionada(ventaId))
                        throw new InvalidOperationException("Esta orden debe finalizarse desde Seguimiento después de contestación.");
                    var servicio = db.GTSERVICIOS.First(s => s.idServicio == venta.idServicio);
                    string error;
                    if (GestionTributaria.HerenciaStore.EsHerencia(servicio.idServicio, servicio.descripcion)
                        && !GestionTributaria.HerenciaStore.PuedeFinalizar(ventaId, out error))
                        throw new InvalidOperationException(error);
                    if (GestionTributaria.AnexoPatrimonialStore.EsAnexoPatrimonial(servicio.idServicio, servicio.descripcion)
                        && !GestionTributaria.AnexoPatrimonialStore.ObtenerEstadoAnalisis(ventaId).PuedeFinalizar)
                        throw new InvalidOperationException("Complete la validación del Anexo Patrimonial antes de finalizar.");
                }

                bool retornarAComercial = estado == "1" && !esVentaDevoluciones;
                venta.estadoProceso = estado == "1" ? 1 : 3;
                if (retornarAComercial)
                    venta.asignacionUsuario = null;
                else
                    venta.asignacionUsuario = estado == "3" ? (int?)null : venta.asignacionUsuario.GetValueOrDefault() > 0
                        ? venta.asignacionUsuario : usuarioId;

                if (anterior != venta.estadoProceso)
                    GestionTributaria.HistorialDevueltasService.Registrar(db, ventaId, anterior,
                        venta.estadoProceso.Value, estado == "1" ? "FINALIZAR" : "REABRIR",
                        retornarAComercial
                            ? "Servicio finalizado por Servicio al Cliente. Retorno a flujo comercial."
                            : (estado == "1" ? "Servicio finalizado por Servicio al Cliente." : "Servicio reabierto en Servicio al Cliente."),
                        usuarioId);

                db.SaveChanges();

                if (retornarAComercial)
                {
                    db.Database.ExecuteSqlCommand(@"
                        UPDATE GTCLIENTESSERVICIOS
                           SET FechaFinalizacionAnalisis = COALESCE(FechaFinalizacionAnalisis, GETDATE()),
                               FechaLimiteCobroComercial = COALESCE(FechaLimiteCobroComercial, DATEADD(DAY, 10, GETDATE()))
                         WHERE sec = @venta", new SqlParameter("@venta", ventaId));

                    List<int> comerciales = ObtenerReceptoresComerciales(db, venta);
                    CrearNotificaciones(db, ventaId, usuarioId, comerciales,
                        "Servicio finalizado por Servicio al Cliente. Comercial dispone de 10 días para cobrar el saldo pendiente.", "FLUJO",
                        NotificacionesAutomaticasService.FinalizadaCobroComercial,
                        "Servicio al Cliente finalizó el servicio. Comercial dispone de 10 días para cobrar el saldo pendiente.");
                    db.SaveChanges();
                }

                transaccion.Commit();

                if (retornarAComercial)
                {
                    try { Cliente360ActividadService.RegistrarVenta(ventaId, usuarioId, "Servicio finalizado por Servicio al Cliente"); }
                    catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("GestionarServicioCliente actividad: " + ex.Message); }
                    try { ActualizarEstadoPago(ventaId); }
                    catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("GestionarServicioCliente ActualizarEstadoPago: " + ex.Message); }
                    try { new Clases.CobranzaDataAccess().SincronizarDocumentos(true); }
                    catch (Exception ex) { System.Diagnostics.Trace.TraceWarning("GestionarServicioCliente SincronizarDocumentos: " + ex.Message); }
                }

                return true;
            }
        }

        public static bool FinalizarVenta(int idVenta, int emisorId)
        {
            if (GestionTributaria.OrdenesDevolucionesGestionService.EsGestionada(idVenta))
                throw new InvalidOperationException("Esta orden solo puede finalizarse manualmente después de CONTESTACIÓN en Seguimiento.");
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                Datos.GTCLIENTESSERVICIOS venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(a => a.sec == idVenta);
                if (venta == null || EsCotizacion(venta))
                    return false;

                if (GestionTributaria.ArrastreIvaRepository.EsServicioAutorizado(venta.idServicio.GetValueOrDefault())
                    && db.Database.SqlQuery<int>("SELECT COUNT(*) FROM dbo.GTORDENESDEVOLUCIONES WHERE VentaId=@venta",
                        new SqlParameter("@venta", idVenta)).Single() > 0)
                    throw new InvalidOperationException("Finalice el análisis de arrastre desde el cierre del paso 9. La orden debe volver a Órdenes Devoluciones antes de Seguimiento.");

                if (venta.estadoProceso == 3)
                    return GestionarServicioCliente(idVenta, emisorId, "1");

                using (var transaccion = db.Database.BeginTransaction())
                {
                    venta.estadoProceso = 1;
                    venta.asignacionUsuario = null;
                    db.SaveChanges();
                    db.Database.ExecuteSqlCommand(@"
                        UPDATE GTCLIENTESSERVICIOS
                           SET FechaFinalizacionAnalisis = COALESCE(FechaFinalizacionAnalisis, GETDATE()),
                               FechaLimiteCobroComercial = COALESCE(FechaLimiteCobroComercial, DATEADD(DAY, 10, GETDATE()))
                         WHERE sec = @id", new SqlParameter("@id", idVenta));
                    transaccion.Commit();
                }

                try
                {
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
            try
            {
                GestionTributaria.SaldoFavorRentaService.SincronizarDeclaracionFinalizada(idVenta, emisorId);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("SincronizarSaldoFavor FinalizarVenta: " + ex.Message);
            }
            return true;
        }

        internal sealed class ResumenEconomicoVenta
        {
            public int VentaId { get; set; }
            public string Proceso { get; set; }
            public string Cliente { get; set; }
            public string Servicio { get; set; }
            public decimal TotalVenta { get; set; }
            public decimal Anticipo { get; set; }
            public decimal TotalPagado { get; set; }
            public decimal SaldoPendiente { get; set; }
            public string CondicionPago { get; set; }
            public string EstadoPago { get; set; }
        }

        internal static ResumenEconomicoVenta ObtenerResumenEconomico(int ventaId)
        {
            if (ventaId <= 0) return null;
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                bool condonaciones = db.Database.SqlQuery<int>(@"SELECT CASE WHEN OBJECT_ID('dbo.GTLiquidacionDevolucionDetalleDeuda','U') IS NOT NULL
 AND OBJECT_ID('dbo.GTLiquidacionDevolucion','U') IS NOT NULL THEN 1 ELSE 0 END").Single() == 1;
                string condonadoSql = condonaciones ? @"ISNULL((SELECT SUM(detalle.MontoCondonado)
FROM dbo.GTLiquidacionDevolucionDetalleDeuda detalle JOIN dbo.GTLiquidacionDevolucion l ON l.Id=detalle.LiquidacionId
JOIN dbo.CobranzaDocumento deuda ON deuda.IdDocumentoCartera=detalle.IdDocumentoCartera
WHERE l.Estado='PAGADA' AND deuda.OrigenDocumento='GTCLIENTESSERVICIOS' AND deuda.IdOrigen=s.sec),0)" : "CAST(0 AS decimal(18,2))";

                string sql = @"
                    SELECT
                        s.sec AS VentaId,
                        ISNULL(NULLIF(LTRIM(RTRIM(s.proceso)), ''), CONVERT(varchar(20), s.sec)) AS Proceso,
                        ISNULL(c.nombreRazonSocial, '') AS Cliente,
                        ISNULL(sv.descripcion, '') AS Servicio,
                        CAST(ISNULL(s.total, 0) AS decimal(18,2)) AS TotalVenta,
                        CAST(ISNULL(s.anticipo, 0) AS decimal(18,2)) AS Anticipo,
                        CAST(
                            ISNULL((SELECT SUM(p.pago) FROM dbo.GTPAGOSERVICIOS p
                                    WHERE p.idServicio = s.sec AND ISNULL(p.estado, '') <> 'ELIMINADO' AND ISNULL(p.estado, '') <> 'ANULADO'), 0)
                          + ISNULL((SELECT SUM(cp.MontoPagado)
                                    FROM dbo.CobranzaDocumento d
                                    INNER JOIN dbo.CobranzaPago cp ON cp.IdDocumentoCartera = d.IdDocumentoCartera
                                    WHERE d.OrigenDocumento = 'GTCLIENTESSERVICIOS' AND d.IdOrigen = s.sec
                                      AND ISNULL(cp.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')), 0)
                        AS decimal(18,2)) AS TotalPagado,
                        CAST(CASE
                            WHEN ISNULL(s.total, 0) - ISNULL(s.anticipo, 0) - " + condonadoSql + @"
                                 - ISNULL((SELECT SUM(p.pago) FROM dbo.GTPAGOSERVICIOS p
                                           WHERE p.idServicio = s.sec AND ISNULL(p.estado, '') <> 'ELIMINADO' AND ISNULL(p.estado, '') <> 'ANULADO'), 0)
                                 - ISNULL((SELECT SUM(cp.MontoPagado)
                                           FROM dbo.CobranzaDocumento d
                                           INNER JOIN dbo.CobranzaPago cp ON cp.IdDocumentoCartera = d.IdDocumentoCartera
                                           WHERE d.OrigenDocumento = 'GTCLIENTESSERVICIOS' AND d.IdOrigen = s.sec
                                             AND ISNULL(cp.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')), 0) < 0
                            THEN 0
                            ELSE ISNULL(s.total, 0) - ISNULL(s.anticipo, 0) - " + condonadoSql + @"
                                 - ISNULL((SELECT SUM(p.pago) FROM dbo.GTPAGOSERVICIOS p
                                           WHERE p.idServicio = s.sec AND ISNULL(p.estado, '') <> 'ELIMINADO' AND ISNULL(p.estado, '') <> 'ANULADO'), 0)
                                 - ISNULL((SELECT SUM(cp.MontoPagado)
                                           FROM dbo.CobranzaDocumento d
                                           INNER JOIN dbo.CobranzaPago cp ON cp.IdDocumentoCartera = d.IdDocumentoCartera
                                           WHERE d.OrigenDocumento = 'GTCLIENTESSERVICIOS' AND d.IdOrigen = s.sec
                                             AND ISNULL(cp.Estado, 'REGISTRADO') NOT IN ('ANULADO', 'ELIMINADO')), 0)
                        END AS decimal(18,2)) AS SaldoPendiente,
                        CASE TRY_CONVERT(int, s.condicionesPago)
                            WHEN 1 THEN N'Contado'
                            WHEN 2 THEN N'Crédito'
                            WHEN 3 THEN N'Sin anticipo'
                            ELSE N'No especificada'
                        END AS CondicionPago,
                        UPPER(LTRIM(RTRIM(ISNULL(NULLIF(s.EstadoPago, ''), CASE WHEN ISNULL(s.total, 0) - ISNULL(s.anticipo, 0) <= 0 THEN 'PAGADA' ELSE 'PENDIENTE' END)))) AS EstadoPago
                    FROM dbo.GTCLIENTESSERVICIOS s
                    LEFT JOIN dbo.CLIENTES c ON c.codCliente = s.idCliente
                    LEFT JOIN dbo.GTSERVICIOS sv ON sv.idServicio = s.idServicio
                    WHERE s.sec = @venta";

                return db.Database.SqlQuery<ResumenEconomicoVenta>(sql, new SqlParameter("@venta", ventaId)).FirstOrDefault();
            }
        }

        internal static void ActualizarEstadoPago(int idVenta)
        {
            using (Datos.DB_9AE444_facturacionAvEntities db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ActualizarEstadoPago(db, idVenta);
            }
        }

        internal static void ActualizarEstadoPago(Datos.DB_9AE444_facturacionAvEntities db, int idVenta)
        {
            ActualizarEstadosPago(db, "s.sec = @id", new SqlParameter("@id", idVenta));
        }

        internal static void ActualizarEstadosPagoOrdenes(Datos.DB_9AE444_facturacionAvEntities db)
        {
            ActualizarEstadosPago(db, GestionTributaria.OrdenesDevolucionesGestionService.OrdenGestionadaSql
                + @" AND EXISTS(SELECT 1 FROM dbo.CobranzaDocumento d
                    WHERE d.OrigenDocumento='GTCLIENTESSERVICIOS' AND d.IdOrigen=s.sec)");
        }

        private static void ActualizarEstadosPago(Datos.DB_9AE444_facturacionAvEntities db, string filtro, params object[] parametros)
        {
            bool esquemaOrdenes = db.Database.SqlQuery<int>(@"SELECT CASE WHEN OBJECT_ID('dbo.GTOrdenDevolucionGestion','U') IS NOT NULL
                AND OBJECT_ID('dbo.GTCLIENTEGRUPOTERCERAEDAD','U') IS NOT NULL THEN 1 ELSE 0 END").Single() == 1;
            string grupo2 = esquemaOrdenes ? GestionTributaria.OrdenesDevolucionesGestionService.Grupo2GestionadoSql : "1=0";
            string ordenGestionada = esquemaOrdenes ? GestionTributaria.OrdenesDevolucionesGestionService.OrdenGestionadaSql : "1=0";
            bool condonaciones = db.Database.SqlQuery<int>(@"SELECT CASE WHEN OBJECT_ID('dbo.GTLiquidacionDevolucionDetalleDeuda','U') IS NOT NULL
 AND OBJECT_ID('dbo.GTLiquidacionDevolucion','U') IS NOT NULL THEN 1 ELSE 0 END").Single() == 1;
            db.Database.ExecuteSqlCommand(ConsultaEstadosPago(filtro, grupo2, ordenGestionada, condonaciones), parametros);
        }

        internal static void ActualizarEstadoPago(SqlConnection cn, SqlTransaction tx, int ventaId)
        {
            bool esquema;
            using (var cmd = new SqlCommand(@"SELECT CASE WHEN OBJECT_ID('dbo.GTOrdenDevolucionGestion','U') IS NOT NULL
 AND OBJECT_ID('dbo.GTCLIENTEGRUPOTERCERAEDAD','U') IS NOT NULL THEN 1 ELSE 0 END;", cn, tx))
                esquema = Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            string grupo2 = esquema ? GestionTributaria.OrdenesDevolucionesGestionService.Grupo2GestionadoSql : "1=0";
            string gestionada = esquema ? GestionTributaria.OrdenesDevolucionesGestionService.OrdenGestionadaSql : "1=0";
            bool condonaciones;
            using (var cmd = new SqlCommand(@"SELECT CASE WHEN OBJECT_ID('dbo.GTLiquidacionDevolucionDetalleDeuda','U') IS NOT NULL
 AND OBJECT_ID('dbo.GTLiquidacionDevolucion','U') IS NOT NULL THEN 1 ELSE 0 END;", cn, tx))
                condonaciones = Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            using (var cmd = new SqlCommand(ConsultaEstadosPago("s.sec=@venta", grupo2, gestionada, condonaciones), cn, tx))
            {
                cmd.Parameters.AddWithValue("@venta", ventaId);
                cmd.ExecuteNonQuery();
            }
        }

        private static string ConsultaEstadosPago(string filtro, string grupo2, string ordenGestionada, bool condonaciones)
        {
            string condonado = condonaciones ? @"ISNULL((SELECT SUM(detalle.MontoCondonado)
FROM dbo.GTLiquidacionDevolucionDetalleDeuda detalle JOIN dbo.GTLiquidacionDevolucion l ON l.Id=detalle.LiquidacionId
JOIN dbo.CobranzaDocumento deuda ON deuda.IdDocumentoCartera=detalle.IdDocumentoCartera
WHERE l.Estado='PAGADA' AND deuda.OrigenDocumento='GTCLIENTESSERVICIOS' AND deuda.IdOrigen=s.sec),0)" : "0";
            return @"
                    ;WITH Pagos AS
                    (
                        SELECT s.sec,
                               ISNULL((SELECT SUM(p.pago) FROM GTPAGOSERVICIOS p
                                       WHERE p.idServicio = s.sec AND ISNULL(p.estado, '') <> 'ELIMINADO'
                                         AND (ISNULL(p.estado, '') <> 'ANULADO' OR NOT (" + ordenGestionada + @"))), 0)
                             + ISNULL((SELECT SUM(cp.MontoPagado)
                                       FROM CobranzaDocumento d
                                       INNER JOIN CobranzaPago cp ON cp.IdDocumentoCartera = d.IdDocumentoCartera
                                       WHERE d.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                                         AND d.IdOrigen = s.sec
                                         AND ISNULL(cp.Estado, 'REGISTRADO') NOT IN ('ANULADO','ELIMINADO')), 0) AS Pagado,
                               ISNULL(s.total, 0) - CASE WHEN " + grupo2 + @" THEN 0 ELSE ISNULL(s.anticipo, 0) END - " + condonado + @" AS SaldoBase
                        FROM GTCLIENTESSERVICIOS s WHERE " + filtro + @"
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
                    INNER JOIN Pagos p ON p.sec = s.sec;";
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
            List<int> habilitados = db.Usuario.Where(a => (a.tipoUsuario == 5 || a.tipoUsuario == 8) && a.usu_estado == "A")
                .Select(a => a.usu_secuencial).ToList();
            return habilitados.Contains(ejecutivo) ? new List<int> { ejecutivo } : habilitados;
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
                {
                    bool esMensajeDevolucion = eventoAutomatico == NotificacionesAutomaticasService.DevueltaComercial
                        || eventoAutomatico == NotificacionesAutomaticasService.DevueltaServicioCliente
                        || eventoAutomatico == NotificacionesAutomaticasService.DevueltaCobranza
                        || eventoAutomatico == NotificacionesAutomaticasService.RetornadaAnalisis;
                    NotificacionesAutomaticasService.RegistrarConFlujo(db, venta, emisorId, destinatarios,
                        eventoAutomatico, mensajeAutomatico, unica, esMensajeDevolucion, esMensajeDevolucion);
                }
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
