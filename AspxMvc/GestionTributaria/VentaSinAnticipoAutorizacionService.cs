using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;

namespace AspxMvc.GestionTributaria
{
    public sealed class SolicitudVentaSinAnticipoDto
    {
        public int SolicitudId { get; set; }
        public string TipoSolicitud { get { return "SIN_ANTICIPO"; } }
        public int VentaId { get; set; }
        public int OrdenId { get; set; }
        public int ClienteId { get; set; }
        public string ClienteNombre { get; set; }
        public string ClienteIdentificacion { get; set; }
        public string TipoCliente { get; set; }
        public int ServicioId { get; set; }
        public string ServicioNombre { get; set; }
        public string MotivoSolicitud { get; set; }
        public int UsuarioSolicitanteId { get; set; }
        public string UsuarioSolicitanteNombre { get; set; }
        public DateTime FechaSolicitud { get; set; }
        public string FechaSolicitudTexto { get; set; }
        public string Estado { get; set; }
        public int? UsuarioResolucionId { get; set; }
        public string UsuarioResolucionNombre { get; set; }
        public DateTime? FechaResolucion { get; set; }
        public string FechaResolucionTexto { get; set; }
        public string MotivoRechazo { get; set; }
        public bool PuedeResolverUsuarioActual { get; set; }
        public string MotivoBloqueoResolucion { get; set; }
    }

    public sealed class ResumenEstadoSinAnticipoDto
    {
        public bool TieneAutorizacionAprobada { get; set; }
        public bool TieneSolicitudPendiente { get; set; }
        public bool TieneSolicitudRechazada { get; set; }
        public SolicitudVentaSinAnticipoDto UltimaSolicitud { get; set; }
    }

    /// <summary>
    /// Gestiona solicitudes de autorización al Coordinador Comercial (tipoUsuario = 2) para registrar
    /// ventas SIN ANTICIPO en los 4 servicios de reclamos (66, 67, 68, 69).
    /// Reutiliza Xperticia360Atencion, GTOrdenDevolucionHistorial y Mensajes sin alterar la base de datos.
    /// </summary>
    public static class VentaSinAnticipoAutorizacionService
    {
        public const string TipoAtencionSolicitud = "Autorización venta sin anticipo";
        public const string OrigenMensajeSolicitud = "AUTORIZACION_SIN_ANTICIPO";
        public const string OrigenMensajeNotificacion = "NOTIF_SIN_ANTICIPO";
        public const string EstadoPendiente = "PENDIENTE";
        public const string EstadoAprobada = "APROBADA";
        public const string EstadoRechazada = "RECHAZADA";
        public const int PerfilAdministradorId = 1;
        public const int PerfilCoordinadorComercialId = 2;
        public const int PerfilGerenciaGeneralId = 13;

        private static string CadenaConexion
        {
            get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; }
        }

        public static bool UsuarioEstaExento(int usuarioId)
        {
            if (usuarioId <= 0) return false;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                return EsUsuarioExentoEnConexion(cn, null, usuarioId);
            }
        }

        private static bool EsUsuarioExentoEnConexion(SqlConnection cn, SqlTransaction tx, int usuarioId)
        {
            if (usuarioId <= 0) return false;
            const string sql = @"
                SELECT COUNT(1)
                FROM dbo.Usuario U
                INNER JOIN dbo.USUARIOTIPO UT ON UT.idTipoUsuario = U.tipoUsuario AND ISNULL(UT.estado, 0) = 1
                WHERE U.usu_secuencial = @u
                  AND U.usu_estado = 'A'
                  AND U.tipoUsuario IN (@admin, @coord, @ger);";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                cmd.Parameters.Add("@admin", SqlDbType.Int).Value = PerfilAdministradorId;
                cmd.Parameters.Add("@coord", SqlDbType.Int).Value = PerfilCoordinadorComercialId;
                cmd.Parameters.Add("@ger", SqlDbType.Int).Value = PerfilGerenciaGeneralId;
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        public static bool UsuarioPuedeResolver(int usuarioId)
        {
            if (usuarioId <= 0) return false;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                return EsUsuarioCoordinadorComercialEnConexion(cn, null, usuarioId);
            }
        }

        private static bool EsUsuarioCoordinadorComercialEnConexion(SqlConnection cn, SqlTransaction tx, int usuarioId)
        {
            if (usuarioId <= 0) return false;
            const string sql = @"
                SELECT COUNT(1)
                FROM dbo.Usuario U
                INNER JOIN dbo.USUARIOTIPO UT ON UT.idTipoUsuario = U.tipoUsuario AND ISNULL(UT.estado, 0) = 1
                WHERE U.usu_secuencial = @u
                  AND U.usu_estado = 'A'
                  AND U.tipoUsuario = @perfil;";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                cmd.Parameters.Add("@perfil", SqlDbType.Int).Value = PerfilCoordinadorComercialId;
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private static List<int> ObtenerCoordinadoresComerciales(SqlConnection cn, SqlTransaction tx, int usuarioExcluir)
        {
            var ids = new List<int>();
            const string sql = @"
                SELECT U.usu_secuencial
                FROM dbo.Usuario U
                INNER JOIN dbo.USUARIOTIPO UT ON UT.idTipoUsuario = U.tipoUsuario AND ISNULL(UT.estado, 0) = 1
                WHERE U.usu_estado = 'A'
                  AND U.tipoUsuario = @perfil
                  AND U.usu_secuencial <> @excluir
                ORDER BY U.usu_secuencial;";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@perfil", SqlDbType.Int).Value = PerfilCoordinadorComercialId;
                cmd.Parameters.Add("@excluir", SqlDbType.Int).Value = usuarioExcluir;
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read()) ids.Add(rd.GetInt32(0));
                }
            }
            return ids;
        }

        private static string ObtenerTipoClientePorServicio(int servicioId)
        {
            return (servicioId == OrdenesDevolucionesService.ServicioRetencionIvaEmpresasId
                || servicioId == OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId)
                ? "Empresa"
                : "Natural";
        }

        public static SolicitudVentaSinAnticipoDto CrearSolicitud(int ventaId, int usuarioSolicitanteId, string motivoSolicitud)
        {
            if (ventaId <= 0)
                throw new InvalidOperationException("Identificador de venta no válido.");
            if (usuarioSolicitanteId <= 0)
                throw new InvalidOperationException("Sesión de usuario no válida.");

            string motivoLimpio = (motivoSolicitud ?? string.Empty).Trim();
            if (motivoLimpio.Length > 400)
                motivoLimpio = motivoLimpio.Substring(0, 400);

            int solicitudId;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        string nombreSolicitante;
                        using (var cmdU = new SqlCommand("SELECT TOP 1 LTRIM(RTRIM(usu_nombre)) FROM dbo.Usuario WHERE usu_secuencial=@u AND usu_estado='A'", cn, tx))
                        {
                            cmdU.Parameters.Add("@u", SqlDbType.Int).Value = usuarioSolicitanteId;
                            object valU = cmdU.ExecuteScalar();
                            if (valU == null || valU == DBNull.Value)
                                throw new InvalidOperationException("El usuario solicitante no está activo en el sistema.");
                            nombreSolicitante = Convert.ToString(valU).Trim();
                        }

                        if (EsUsuarioExentoEnConexion(cn, tx, usuarioSolicitanteId))
                            throw new InvalidOperationException("Su perfil (Coordinador Comercial, Administrador o Gerencia) está habilitado para seleccionar SIN ANTICIPO directamente sin solicitar autorización.");

                        int ordenId, clienteId, servicioId;
                        string clienteNombre, identificacion, servicioNombre, estadoOrden, etapa, aceptacion, departamento;
                        bool vendido;

                        const string sqlInfo = @"
                            SELECT TOP 1
                                O.Id AS OrdenId,
                                V.idCliente AS ClienteId,
                                V.idServicio AS ServicioId,
                                ISNULL(V.vendido, 0) AS Vendido,
                                ISNULL(O.Estado, '') AS EstadoOrden,
                                ISNULL(G.Etapa, 'ACEPTADA') AS Etapa,
                                ISNULL(G.Aceptacion, 'ACEPTADA') AS Aceptacion,
                                ISNULL(G.Departamento, 'COMERCIAL') AS Departamento,
                                ISNULL(C.nombreRazonSocial, N'') AS ClienteNombre,
                                ISNULL(C.numeroIdentificacion, N'') AS Identificacion,
                                ISNULL(S.descripcion, N'') AS ServicioNombre
                            FROM dbo.GTCLIENTESSERVICIOS V WITH (UPDLOCK, HOLDLOCK)
                            INNER JOIN dbo.GTORDENESDEVOLUCIONES O WITH (UPDLOCK, HOLDLOCK) ON O.VentaId = V.sec
                            INNER JOIN dbo.CLIENTES C ON C.codCliente = V.idCliente
                            INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = V.idServicio
                            LEFT JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId = O.Id
                            WHERE V.sec = @ventaId;";

                        using (var cmdInfo = new SqlCommand(sqlInfo, cn, tx))
                        {
                            cmdInfo.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                            using (var rd = cmdInfo.ExecuteReader())
                            {
                                if (!rd.Read())
                                    throw new InvalidOperationException("No se encontró la venta u orden asociada.");
                                ordenId = Convert.ToInt32(rd["OrdenId"]);
                                clienteId = Convert.ToInt32(rd["ClienteId"]);
                                servicioId = Convert.ToInt32(rd["ServicioId"]);
                                vendido = Convert.ToBoolean(rd["Vendido"]);
                                estadoOrden = Convert.ToString(rd["EstadoOrden"]).Trim();
                                etapa = Convert.ToString(rd["Etapa"]).Trim();
                                aceptacion = Convert.ToString(rd["Aceptacion"]).Trim();
                                departamento = Convert.ToString(rd["Departamento"]).Trim();
                                clienteNombre = Convert.ToString(rd["ClienteNombre"]).Trim();
                                identificacion = Convert.ToString(rd["Identificacion"]).Trim();
                                servicioNombre = Convert.ToString(rd["ServicioNombre"]).Trim();
                            }
                        }

                        if (!OrdenesDevolucionesService.EsServicioReclamoId(servicioId))
                            throw new InvalidOperationException("La autorización de venta sin anticipo aplica únicamente a los servicios de Devolución de Retención de IVA y Reclamo de Renta.");
                        if (vendido || !string.Equals(estadoOrden, OrdenesDevolucionesService.EstadoPreanalisis, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("La venta ya fue cerrada o no se encuentra en etapa de registro definitivo.");
                        if (!string.Equals(etapa, "ACEPTADA", StringComparison.OrdinalIgnoreCase) || !string.Equals(aceptacion, "ACEPTADA", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException("La orden debe estar en estado ACEPTADA antes de solicitar autorización sin anticipo.");

                        var existentePend = BuscarUltimaSolicitudEnConexion(cn, tx, ventaId, EstadoPendiente);
                        if (existentePend != null)
                            throw new InvalidOperationException("Ya existe una solicitud pendiente de autorización (#" + existentePend.SolicitudId + ") para esta venta.");

                        var existenteAprob = BuscarUltimaSolicitudEnConexion(cn, tx, ventaId, EstadoAprobada);
                        if (existenteAprob != null)
                            throw new InvalidOperationException("Esta venta ya cuenta con una autorización aprobada (#" + existenteAprob.SolicitudId + ") para registrarse sin anticipo.");

                        var coordinadores = ObtenerCoordinadoresComerciales(cn, tx, usuarioSolicitanteId);
                        if (coordinadores.Count == 0)
                            throw new InvalidOperationException("No existe un usuario activo con perfil Coordinador Comercial disponible para autorizar la solicitud.");

                        DateTime ahora = DateTime.Now;
                        string tipoCliente = ObtenerTipoClientePorServicio(servicioId);
                        var dto = new SolicitudVentaSinAnticipoDto
                        {
                            VentaId = ventaId,
                            OrdenId = ordenId,
                            ClienteId = clienteId,
                            ClienteNombre = clienteNombre,
                            ClienteIdentificacion = identificacion,
                            TipoCliente = tipoCliente,
                            ServicioId = servicioId,
                            ServicioNombre = servicioNombre,
                            MotivoSolicitud = motivoLimpio,
                            UsuarioSolicitanteId = usuarioSolicitanteId,
                            UsuarioSolicitanteNombre = nombreSolicitante,
                            FechaSolicitud = ahora,
                            FechaSolicitudTexto = ahora.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture),
                            Estado = EstadoPendiente
                        };

                        string json = Serializar(dto);
                        const string sqlIns = @"
                            INSERT INTO dbo.Xperticia360Atencion
                                (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Comentario,
                                 ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes, Estado)
                            VALUES
                                (@clienteId, @usuarioId, @fecha, @tipo, @comentario,
                                 NULL, NULL, NULL, NULL, @estado);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

                        using (var cmdIns = new SqlCommand(sqlIns, cn, tx))
                        {
                            cmdIns.Parameters.Add("@clienteId", SqlDbType.Int).Value = clienteId;
                            cmdIns.Parameters.Add("@usuarioId", SqlDbType.Int).Value = usuarioSolicitanteId;
                            cmdIns.Parameters.Add("@fecha", SqlDbType.DateTime).Value = ahora;
                            cmdIns.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                            cmdIns.Parameters.Add("@comentario", SqlDbType.NVarChar, 2000).Value = json;
                            cmdIns.Parameters.Add("@estado", SqlDbType.NVarChar, 30).Value = EstadoPendiente;
                            solicitudId = Convert.ToInt32(cmdIns.ExecuteScalar());
                        }

                        dto.SolicitudId = solicitudId;
                        ActualizarSolicitudEnConexion(cn, tx, solicitudId, EstadoPendiente, dto);

                        RegistrarHistorialOrden(cn, tx, ordenId, etapa, departamento,
                            string.Format("Solicitud #{0}: Autorización de venta sin anticipo enviada al Coordinador Comercial.{1}",
                                solicitudId, string.IsNullOrEmpty(motivoLimpio) ? "" : " Motivo: " + motivoLimpio),
                            usuarioSolicitanteId);

                        string msgTexto = string.Format(CultureInfo.GetCultureInfo("es-EC"),
                            "Solicitud de autorización de venta SIN ANTICIPO #{0} · Venta #{1} (Orden #{2}) · Servicio: {3} · Cliente ({4}): {5} · Solicitado por: {6} ({7}){8}",
                            solicitudId, ventaId, ordenId, servicioNombre, tipoCliente, clienteNombre, nombreSolicitante, dto.FechaSolicitudTexto,
                            string.IsNullOrEmpty(motivoLimpio) ? "" : " · Motivo: " + motivoLimpio);

                        InsertarMensajesBandeja(cn, tx, usuarioSolicitanteId, coordinadores, msgTexto,
                            solicitudId, OrigenMensajeSolicitud, EstadoPendiente, ventaId);

                        tx.Commit();
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }

            return ObtenerSolicitudPorId(solicitudId, usuarioSolicitanteId);
        }

        public static SolicitudVentaSinAnticipoDto ResolverSolicitud(int solicitudId, int usuarioResolutorId, bool aprobar, string motivoRechazo)
        {
            if (solicitudId <= 0)
                throw new InvalidOperationException("Identificador de solicitud no válido.");
            if (usuarioResolutorId <= 0)
                throw new InvalidOperationException("Sesión de usuario no válida.");

            string motivoLimpio = (motivoRechazo ?? string.Empty).Trim();
            if (!aprobar && motivoLimpio.Length < 5)
                throw new InvalidOperationException("Debe ingresar un motivo de rechazo (mínimo 5 caracteres).");
            if (motivoLimpio.Length > 350)
                motivoLimpio = motivoLimpio.Substring(0, 350);

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        if (!EsUsuarioCoordinadorComercialEnConexion(cn, tx, usuarioResolutorId))
                            throw new InvalidOperationException("Solo un Coordinador Comercial activo puede aprobar o rechazar solicitudes de venta sin anticipo.");

                        string nombreResolutor;
                        using (var cmdNom = new SqlCommand("SELECT TOP 1 LTRIM(RTRIM(usu_nombre)) FROM dbo.Usuario WHERE usu_secuencial=@u", cn, tx))
                        {
                            cmdNom.Parameters.Add("@u", SqlDbType.Int).Value = usuarioResolutorId;
                            nombreResolutor = Convert.ToString(cmdNom.ExecuteScalar()).Trim();
                        }

                        SolicitudVentaSinAnticipoDto sol = null;
                        using (var cmdRead = new SqlCommand(@"
                            SELECT TOP 1 Id, Estado, Comentario
                            FROM dbo.Xperticia360Atencion WITH (UPDLOCK, HOLDLOCK)
                            WHERE Id = @id AND TipoAtencion = @tipo;", cn, tx))
                        {
                            cmdRead.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                            cmdRead.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                            using (var rd = cmdRead.ExecuteReader())
                            {
                                if (!rd.Read())
                                    throw new InvalidOperationException("No se encontró la solicitud #" + solicitudId + ".");
                                sol = Deserializar(Convert.ToString(rd["Comentario"]), solicitudId, Convert.ToString(rd["Estado"]));
                            }
                        }

                        if (sol == null || sol.VentaId <= 0)
                            throw new InvalidOperationException("La solicitud #" + solicitudId + " tiene datos incompletos.");
                        if (!string.Equals(sol.Estado, EstadoPendiente, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidOperationException(string.Format("La solicitud #{0} ya fue {1} anteriormente por {2} el {3}.",
                                solicitudId, sol.Estado, sol.UsuarioResolucionNombre ?? "otro usuario", sol.FechaResolucionTexto ?? ""));
                        if (sol.UsuarioSolicitanteId == usuarioResolutorId)
                            throw new InvalidOperationException("El usuario solicitante no puede resolver su propia solicitud.");

                        string etapaActual = "ACEPTADA", deptoActual = "COMERCIAL";
                        using (var cmdOrden = new SqlCommand(@"
                            SELECT TOP 1 ISNULL(O.Estado, '') AS EstadoOrden,
                                   ISNULL(G.Etapa, 'ACEPTADA') AS Etapa,
                                   ISNULL(G.Departamento, 'COMERCIAL') AS Departamento,
                                   ISNULL(V.vendido, 0) AS Vendido
                            FROM dbo.GTORDENESDEVOLUCIONES O WITH (UPDLOCK, HOLDLOCK)
                            INNER JOIN dbo.GTCLIENTESSERVICIOS V WITH (UPDLOCK, HOLDLOCK) ON V.sec = O.VentaId
                            LEFT JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId = O.Id
                            WHERE V.sec = @ventaId;", cn, tx))
                        {
                            cmdOrden.Parameters.Add("@ventaId", SqlDbType.Int).Value = sol.VentaId;
                            using (var rd = cmdOrden.ExecuteReader())
                            {
                                if (!rd.Read())
                                    throw new InvalidOperationException("No se encontró la venta #" + sol.VentaId + " asociada.");
                                if (Convert.ToBoolean(rd["Vendido"]) || !string.Equals(Convert.ToString(rd["EstadoOrden"]).Trim(), OrdenesDevolucionesService.EstadoPreanalisis, StringComparison.OrdinalIgnoreCase))
                                    throw new InvalidOperationException("La venta asociada ya fue cerrada o cambió de estado.");
                                etapaActual = Convert.ToString(rd["Etapa"]).Trim();
                                deptoActual = Convert.ToString(rd["Departamento"]).Trim();
                            }
                        }

                        DateTime ahora = DateTime.Now;
                        string nuevoEstado = aprobar ? EstadoAprobada : EstadoRechazada;
                        sol.Estado = nuevoEstado;
                        sol.UsuarioResolucionId = usuarioResolutorId;
                        sol.UsuarioResolucionNombre = nombreResolutor;
                        sol.FechaResolucion = ahora;
                        sol.FechaResolucionTexto = ahora.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
                        sol.MotivoRechazo = aprobar ? string.Empty : motivoLimpio;

                        ActualizarSolicitudEnConexion(cn, tx, solicitudId, nuevoEstado, sol);

                        using (var cmdUpdMsg = new SqlCommand(@"
                            UPDATE dbo.Mensajes
                            SET estado = @estado, Leido = 1
                            WHERE MensajePadreID = @solId AND origen = @origen;", cn, tx))
                        {
                            cmdUpdMsg.Parameters.Add("@estado", SqlDbType.VarChar, 50).Value = nuevoEstado;
                            cmdUpdMsg.Parameters.Add("@solId", SqlDbType.Int).Value = solicitudId;
                            cmdUpdMsg.Parameters.Add("@origen", SqlDbType.VarChar, 50).Value = OrigenMensajeSolicitud;
                            cmdUpdMsg.ExecuteNonQuery();
                        }

                        string histObs = aprobar
                            ? string.Format("Solicitud #{0} APROBADA por Coordinador Comercial ({1}): habilitada venta SIN ANTICIPO.", solicitudId, nombreResolutor)
                            : string.Format("Solicitud #{0} RECHAZADA por Coordinador Comercial ({1}): se mantiene CON ANTICIPO. Motivo: {2}", solicitudId, nombreResolutor, motivoLimpio);
                        RegistrarHistorialOrden(cn, tx, sol.OrdenId, etapaActual, deptoActual, histObs, usuarioResolutorId);

                        string msgNotif = aprobar
                            ? string.Format("APROBADA: Solicitud de venta SIN ANTICIPO #{0} para Venta #{1} ({2} · {3}). Autorizado por {4}. Ya puede registrar la venta sin anticipo.",
                                solicitudId, sol.VentaId, sol.ClienteNombre, sol.ServicioNombre, nombreResolutor)
                            : string.Format("RECHAZADA: Solicitud de venta SIN ANTICIPO #{0} para Venta #{1} ({2} · {3}). Rechazada por {4}. Motivo: {5}. Debe continuar CON ANTICIPO.",
                                solicitudId, sol.VentaId, sol.ClienteNombre, sol.ServicioNombre, nombreResolutor, motivoLimpio);

                        InsertarMensajesBandeja(cn, tx, usuarioResolutorId, new List<int> { sol.UsuarioSolicitanteId },
                            msgNotif, solicitudId, OrigenMensajeNotificacion, nuevoEstado, sol.VentaId);

                        tx.Commit();
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }

            return ObtenerSolicitudPorId(solicitudId, usuarioResolutorId);
        }

        public static ResumenEstadoSinAnticipoDto ObtenerEstadoParaVenta(int ventaId)
        {
            var res = new ResumenEstadoSinAnticipoDto();
            if (ventaId <= 0) return res;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                var historial = BuscarHistorialEnConexion(cn, null, ventaId);
                if (historial.Count == 0) return res;

                res.UltimaSolicitud = historial.Last();
                res.TieneAutorizacionAprobada = historial.Any(x => string.Equals(x.Estado, EstadoAprobada, StringComparison.OrdinalIgnoreCase));
                res.TieneSolicitudPendiente = historial.Any(x => string.Equals(x.Estado, EstadoPendiente, StringComparison.OrdinalIgnoreCase));
                res.TieneSolicitudRechazada = !res.TieneAutorizacionAprobada && !res.TieneSolicitudPendiente
                    && string.Equals(res.UltimaSolicitud.Estado, EstadoRechazada, StringComparison.OrdinalIgnoreCase);
            }
            return res;
        }

        public static void ValidarPuedeRegistrarSinAnticipo(int ventaId, int usuarioId = 0)
        {
            if (ventaId <= 0)
                throw new InvalidOperationException("Identificador de venta no válido.");

            if (usuarioId > 0 && UsuarioEstaExento(usuarioId))
                return;

            var estado = ObtenerEstadoParaVenta(ventaId);
            if (estado.TieneAutorizacionAprobada)
                return;

            if (estado.TieneSolicitudPendiente)
                throw new InvalidOperationException("La solicitud de autorización para venta SIN ANTICIPO (#" + estado.UltimaSolicitud.SolicitudId + ") sigue PENDIENTE de aprobación del Coordinador Comercial.");

            if (estado.TieneSolicitudRechazada)
                throw new InvalidOperationException("La solicitud de venta SIN ANTICIPO (#" + estado.UltimaSolicitud.SolicitudId + ") fue RECHAZADA por el Coordinador Comercial. Debe registrar la venta CON ANTICIPO.");

            throw new InvalidOperationException("Las ventas de este servicio requieren autorización aprobada del Coordinador Comercial para registrarse SIN ANTICIPO.");
        }

        public static SolicitudVentaSinAnticipoDto ObtenerSolicitudPorId(int solicitudId, int usuarioActualId)
        {
            if (solicitudId <= 0) return null;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                SolicitudVentaSinAnticipoDto dto = null;
                using (var cmd = new SqlCommand("SELECT TOP 1 Id, Estado, Comentario FROM dbo.Xperticia360Atencion WHERE Id=@id AND TipoAtencion=@tipo", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                    cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read()) return null;
                        dto = Deserializar(Convert.ToString(rd["Comentario"]), Convert.ToInt32(rd["Id"]), Convert.ToString(rd["Estado"]));
                    }
                }
                if (dto == null) return null;
                EvaluarPermisoResolucion(cn, dto, usuarioActualId);
                return dto;
            }
        }

        public static List<SolicitudVentaSinAnticipoDto> ListarSolicitudesParaUsuario(int usuarioActualId, string filtroEstado = null)
        {
            var lista = new List<SolicitudVentaSinAnticipoDto>();
            if (usuarioActualId <= 0) return lista;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                bool esCoordinador = EsUsuarioCoordinadorComercialEnConexion(cn, null, usuarioActualId);
                const string sql = @"
                    SELECT A.Id, A.Estado, A.Comentario
                    FROM dbo.Xperticia360Atencion A
                    WHERE A.TipoAtencion = @tipo
                      AND (@filtro IS NULL OR A.Estado = @filtro)
                      AND (@esCoord = 1 OR A.UsuarioId = @usuario)
                    ORDER BY CASE WHEN A.Estado = N'PENDIENTE' THEN 0 ELSE 1 END, A.Id DESC;";
                using (var cmd = new SqlCommand(sql, cn))
                {
                    cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                    cmd.Parameters.Add("@filtro", SqlDbType.NVarChar, 30).Value = string.IsNullOrWhiteSpace(filtroEstado) ? (object)DBNull.Value : filtroEstado.Trim().ToUpperInvariant();
                    cmd.Parameters.Add("@esCoord", SqlDbType.Int).Value = esCoordinador ? 1 : 0;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioActualId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            var dto = Deserializar(Convert.ToString(rd["Comentario"]), Convert.ToInt32(rd["Id"]), Convert.ToString(rd["Estado"]));
                            if (dto != null) lista.Add(dto);
                        }
                    }
                }
                foreach (var dto in lista)
                    EvaluarPermisoResolucion(cn, dto, usuarioActualId);
            }
            return lista;
        }

        private static void EvaluarPermisoResolucion(SqlConnection cn, SolicitudVentaSinAnticipoDto dto, int usuarioActualId)
        {
            if (dto == null) return;
            if (!string.Equals(dto.Estado, EstadoPendiente, StringComparison.OrdinalIgnoreCase))
            {
                dto.PuedeResolverUsuarioActual = false;
                dto.MotivoBloqueoResolucion = "La solicitud ya fue procesada (" + dto.Estado + ").";
                return;
            }
            if (dto.UsuarioSolicitanteId == usuarioActualId)
            {
                dto.PuedeResolverUsuarioActual = false;
                dto.MotivoBloqueoResolucion = "El solicitante no puede aprobar ni rechazar su propia solicitud.";
                return;
            }
            if (!EsUsuarioCoordinadorComercialEnConexion(cn, null, usuarioActualId))
            {
                dto.PuedeResolverUsuarioActual = false;
                dto.MotivoBloqueoResolucion = "Únicamente el Coordinador Comercial activo puede aprobar o rechazar esta solicitud.";
                return;
            }
            dto.PuedeResolverUsuarioActual = true;
            dto.MotivoBloqueoResolucion = string.Empty;
        }

        private static List<SolicitudVentaSinAnticipoDto> BuscarHistorialEnConexion(SqlConnection cn, SqlTransaction tx, int ventaId)
        {
            var historial = new List<SolicitudVentaSinAnticipoDto>();
            string patronVenta = "\"VentaId\":" + ventaId.ToString(CultureInfo.InvariantCulture);
            const string sql = @"
                SELECT Id, Estado, Comentario
                FROM dbo.Xperticia360Atencion WITH (HOLDLOCK)
                WHERE TipoAtencion = @tipo
                  AND CHARINDEX(@patron, Comentario) > 0
                ORDER BY Id ASC;";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                cmd.Parameters.Add("@patron", SqlDbType.NVarChar, 100).Value = patronVenta;
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        var dto = Deserializar(Convert.ToString(rd["Comentario"]), Convert.ToInt32(rd["Id"]), Convert.ToString(rd["Estado"]));
                        if (dto != null && dto.VentaId == ventaId)
                            historial.Add(dto);
                    }
                }
            }
            return historial;
        }

        private static SolicitudVentaSinAnticipoDto BuscarUltimaSolicitudEnConexion(SqlConnection cn, SqlTransaction tx, int ventaId, string estadoFiltro)
        {
            string patronVenta = "\"VentaId\":" + ventaId.ToString(CultureInfo.InvariantCulture);
            const string sql = @"
                SELECT TOP 20 Id, Estado, Comentario
                FROM dbo.Xperticia360Atencion WITH (HOLDLOCK)
                WHERE TipoAtencion = @tipo
                  AND CHARINDEX(@patron, Comentario) > 0
                  AND (@estado IS NULL OR Estado = @estado)
                ORDER BY Id DESC;";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                cmd.Parameters.Add("@patron", SqlDbType.NVarChar, 100).Value = patronVenta;
                cmd.Parameters.Add("@estado", SqlDbType.NVarChar, 30).Value = string.IsNullOrWhiteSpace(estadoFiltro) ? (object)DBNull.Value : estadoFiltro;
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        var dto = Deserializar(Convert.ToString(rd["Comentario"]), Convert.ToInt32(rd["Id"]), Convert.ToString(rd["Estado"]));
                        if (dto != null && dto.VentaId == ventaId)
                            return dto;
                    }
                }
            }
            return null;
        }

        private static void InsertarMensajesBandeja(SqlConnection cn, SqlTransaction tx, int remitenteId,
            List<int> destinatarios, string mensaje, int solicitudId, string origen, string estado, int ventaId)
        {
            const string sql = @"
                INSERT INTO dbo.Mensajes
                    (RemitenteID, DestinatarioID, Mensaje, FechaEnvio, Leido, MensajePadreID, origen, estado, idServicio)
                VALUES
                    (@rem, @dest, @msg, GETDATE(), 0, @solId, @origen, @estado, @ventaId);";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@rem", SqlDbType.Int).Value = remitenteId;
                var pDest = cmd.Parameters.Add("@dest", SqlDbType.Int);
                cmd.Parameters.Add("@msg", SqlDbType.NVarChar, -1).Value = mensaje;
                cmd.Parameters.Add("@solId", SqlDbType.Int).Value = solicitudId;
                cmd.Parameters.Add("@origen", SqlDbType.VarChar, 50).Value = origen;
                cmd.Parameters.Add("@estado", SqlDbType.VarChar, 50).Value = estado;
                cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                foreach (int d in destinatarios.Distinct())
                {
                    pDest.Value = d;
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static void RegistrarHistorialOrden(SqlConnection cn, SqlTransaction tx, int ordenId,
            string etapa, string departamento, string observacion, int usuarioId)
        {
            const string sql = @"
                IF OBJECT_ID('dbo.GTOrdenDevolucionHistorial','U') IS NOT NULL
                BEGIN
                    INSERT INTO dbo.GTOrdenDevolucionHistorial
                        (OrdenId, Etapa, Departamento, Aceptacion, Observaciones, Evidencia, UsuarioId)
                    VALUES
                        (@ordenId, @etapa, @depto, 'ACEPTADA', @obs, NULL, @usuario);
                END";
            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@ordenId", SqlDbType.Int).Value = ordenId;
                cmd.Parameters.Add("@etapa", SqlDbType.VarChar, 25).Value = string.IsNullOrWhiteSpace(etapa) ? "ACEPTADA" : etapa;
                cmd.Parameters.Add("@depto", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(departamento) ? "COMERCIAL" : departamento;
                cmd.Parameters.Add("@obs", SqlDbType.NVarChar, 2000).Value = observacion.Length > 2000 ? observacion.Substring(0, 2000) : observacion;
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                cmd.ExecuteNonQuery();
            }
        }

        private static void ActualizarSolicitudEnConexion(SqlConnection cn, SqlTransaction tx, int solicitudId, string estado, SolicitudVentaSinAnticipoDto dto)
        {
            using (var cmd = new SqlCommand("UPDATE dbo.Xperticia360Atencion SET Estado=@estado, Comentario=@com WHERE Id=@id AND TipoAtencion=@tipo", cn, tx))
            {
                cmd.Parameters.Add("@estado", SqlDbType.NVarChar, 30).Value = estado;
                cmd.Parameters.Add("@com", SqlDbType.NVarChar, 2000).Value = Serializar(dto);
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionSolicitud;
                cmd.ExecuteNonQuery();
            }
        }

        private static string Serializar(SolicitudVentaSinAnticipoDto dto)
        {
            return new JavaScriptSerializer().Serialize(dto);
        }

        private static SolicitudVentaSinAnticipoDto Deserializar(string json, int id, string estadoTabla)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var dto = new JavaScriptSerializer().Deserialize<SolicitudVentaSinAnticipoDto>(json);
                if (dto == null) return null;
                dto.SolicitudId = id;
                if (!string.IsNullOrWhiteSpace(estadoTabla))
                    dto.Estado = estadoTabla.Trim();
                return dto;
            }
            catch
            {
                return null;
            }
        }
    }
}
