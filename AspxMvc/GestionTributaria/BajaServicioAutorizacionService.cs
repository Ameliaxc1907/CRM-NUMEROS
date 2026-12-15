using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.UI.WebControls;

namespace AspxMvc.GestionTributaria
{
    public static class BajaServicioAutorizacionService
    {
        public const int AdminExcepcionalId = 54;
        public const int GerenteGeneralId = 88;

        public const string EstadoPendienteResponsable = "PENDIENTE_RESPONSABLE";
        public const string EstadoPendienteAprobacion = "PENDIENTE_APROBACION";
        public const string EstadoAprobada = "APROBADA";
        public const string EstadoRechazada = "RECHAZADA";
        public const string EstadoEjecutada = "EJECUTADA";
        public const string EstadoCancelada = "CANCELADA";

        private static readonly HashSet<string> AreasHistoricasValidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "TRIBUTARIA",
            "CONTABLE",
            "COMERCIAL",
            "OTROS",
            "LEGAL",
            "LABORAL"
        };

        public sealed class ResultadoOperacionBaja
        {
            public bool Exito { get; set; }
            public string Mensaje { get; set; }
            public int SolicitudId { get; set; }
            public string Estado { get; set; }
            public int? CoordinadorAsignadoId { get; set; }
            public string AreaCodigo { get; set; }
            public bool RequiereReintento { get; set; }
        }

        public sealed class ResumenVentaParaBaja
        {
            public int VentaId { get; set; }
            public int? ClienteId { get; set; }
            public string ClienteNombre { get; set; }
            public string ClienteIdentificacion { get; set; }
            public int? ServicioId { get; set; }
            public string ServicioNombre { get; set; }
            public string Proceso { get; set; }
            public string LineaServicio { get; set; }
            public string LineaCatalogo { get; set; }
            public string AreaResuelta { get; set; }
            public string EstadoVenta { get; set; }
            public string EstadoEliminado { get; set; }
            public string EstadoAprobado { get; set; }
            public int EstadoProceso { get; set; }
            public bool TieneAnalistaAsignado { get; set; }
            public int CantidadPagos { get; set; }
        }

        public sealed class SolicitudBajaVigenteInfo
        {
            public int SolicitudId { get; set; }
            public int VentaId { get; set; }
            public string Estado { get; set; }
            public int UsuarioSolicitanteId { get; set; }
            public string NombreSolicitante { get; set; }
            public DateTime? FechaSolicitud { get; set; }
        }

        public static SolicitudBajaVigenteInfo ObtenerSolicitudVigente(int ventaId)
        {
            if (ventaId <= 0)
                return null;

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                if (!EsquemaDisponible(conn, null))
                    return null;

                using (SqlCommand cmd = new SqlCommand(
                    @"SELECT TOP (1) S.IdSolicitud, S.VentaId, S.Estado, S.UsuarioSolicitanteId,
                             ISNULL(NULLIF(LTRIM(RTRIM(U.usu_nombre)), ''), 'Asesor #' + CAST(S.UsuarioSolicitanteId AS VARCHAR(20))) AS NombreSolicitante,
                             S.FechaSolicitud
                      FROM dbo.BajaServicioSolicitud S WITH (NOLOCK)
                      LEFT JOIN dbo.Usuario U WITH (NOLOCK) ON U.usu_secuencial = S.UsuarioSolicitanteId
                      WHERE S.VentaId = @ventaId
                        AND S.Estado IN ('PENDIENTE_RESPONSABLE', 'PENDIENTE_APROBACION', 'APROBADA')
                      ORDER BY S.IdSolicitud DESC", conn))
                {
                    cmd.Parameters.AddWithValue("@ventaId", ventaId);
                    using (SqlDataReader rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read())
                            return null;

                        return new SolicitudBajaVigenteInfo
                        {
                            SolicitudId = Convert.ToInt32(rd["IdSolicitud"]),
                            VentaId = Convert.ToInt32(rd["VentaId"]),
                            Estado = Convert.ToString(rd["Estado"]),
                            UsuarioSolicitanteId = Convert.ToInt32(rd["UsuarioSolicitanteId"]),
                            NombreSolicitante = Convert.ToString(rd["NombreSolicitante"]),
                            FechaSolicitud = rd["FechaSolicitud"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(rd["FechaSolicitud"])
                        };
                    }
                }
            }
        }

        public static void ConfigurarControlSolicitudBaja(WebControl control, int ventaId, int usuarioActualId, string claseDeshabilitada = null)
        {
            if (control == null || !control.Visible || ventaId <= 0)
                return;

            SolicitudBajaVigenteInfo vigente = ObtenerSolicitudVigente(ventaId);
            if (vigente == null || vigente.UsuarioSolicitanteId == usuarioActualId)
                return;

            string aviso = string.Format("Este servicio ya fue solicitado de baja por otro asesor ({0}).", vigente.NombreSolicitante);
            control.Enabled = false;
            control.ToolTip = aviso;
            control.Attributes["title"] = aviso;
            control.Attributes["aria-disabled"] = "true";
            control.Attributes["onclick"] = "return false;";
            if (!string.IsNullOrWhiteSpace(claseDeshabilitada))
                control.CssClass = ((control.CssClass ?? string.Empty) + " " + claseDeshabilitada).Trim();

            LinkButton lb = control as LinkButton;
            if (lb != null)
                lb.OnClientClick = "return false;";

            control.Style["color"] = "#64748b";
            control.Style["background-color"] = "#e2e8f0";
            control.Style["border-color"] = "#cbd5e1";
            control.Style["opacity"] = "0.65";
            control.Style["cursor"] = "not-allowed";
            control.Style["pointer-events"] = "none";
        }

        private sealed class UsuarioInfo
        {
            public int Id { get; set; }
            public string Nombre { get; set; }
            public string Estado { get; set; }
            public int TipoUsuario { get; set; }
            public bool EsActivo
            {
                get { return string.Equals((Estado ?? string.Empty).Trim(), "A", StringComparison.OrdinalIgnoreCase); }
            }
        }

        private static string ObtenerConnectionString()
        {
            ConnectionStringSettings cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
            if (cs == null || string.IsNullOrWhiteSpace(cs.ConnectionString))
                throw new InvalidOperationException("No se encontró la cadena de conexión DB_9AE444_facturacionAvConnectionString.");
            return cs.ConnectionString;
        }

        public static bool EsquemaDisponible()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
                {
                    conn.Open();
                    return EsquemaDisponible(conn, null);
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool EsquemaDisponible(SqlConnection conn, SqlTransaction tx)
        {
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT CASE WHEN
                    OBJECT_ID(N'dbo.BajaServicioAreaCoordinador', N'U') IS NOT NULL
                    AND OBJECT_ID(N'dbo.BajaServicioSolicitud', N'U') IS NOT NULL
                    AND OBJECT_ID(N'dbo.BajaServicioHistorial', N'U') IS NOT NULL
                  THEN 1 ELSE 0 END", conn, tx))
            {
                object res = cmd.ExecuteScalar();
                return res != null && Convert.ToInt32(res) == 1;
            }
        }

        public static string NormalizarAreaHistorica(string valor)
        {
            string limpio = (valor ?? string.Empty).Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(limpio))
                return null;

            return AreasHistoricasValidas.Contains(limpio) ? limpio : null;
        }

        public static string ResolverArea(string lineaServicioVenta, string lineaServicioCatalogo)
        {
            string areaVenta = NormalizarAreaHistorica(lineaServicioVenta);
            if (!string.IsNullOrEmpty(areaVenta))
                return areaVenta;

            string areaCatalogo = NormalizarAreaHistorica(lineaServicioCatalogo);
            if (!string.IsNullOrEmpty(areaCatalogo))
                return areaCatalogo;

            return "NO_IDENTIFICADA";
        }

        private static UsuarioInfo ObtenerUsuario(SqlConnection conn, SqlTransaction tx, int usuarioId)
        {
            if (usuarioId <= 0)
                return null;

            using (SqlCommand cmd = new SqlCommand(
                @"SELECT usu_secuencial, usu_nombre, usu_estado, ISNULL(tipoUsuario, 0) AS tipoUsuario
                  FROM dbo.Usuario
                  WHERE usu_secuencial = @id", conn, tx))
            {
                cmd.Parameters.AddWithValue("@id", usuarioId);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (!rd.Read())
                        return null;

                    return new UsuarioInfo
                    {
                        Id = Convert.ToInt32(rd["usu_secuencial"]),
                        Nombre = Convert.ToString(rd["usu_nombre"] ?? string.Empty),
                        Estado = Convert.ToString(rd["usu_estado"] ?? string.Empty),
                        TipoUsuario = Convert.ToInt32(rd["tipoUsuario"])
                    };
                }
            }
        }

        public static bool EsAdministradorExcepcional(int usuarioId)
        {
            if (usuarioId != AdminExcepcionalId)
                return false;

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                UsuarioInfo u = ObtenerUsuario(conn, null, usuarioId);
                return u != null && u.EsActivo && u.TipoUsuario == 1;
            }
        }

        private static bool EsAdministradorExcepcional(SqlConnection conn, SqlTransaction tx, int usuarioId)
        {
            if (usuarioId != AdminExcepcionalId)
                return false;

            UsuarioInfo u = ObtenerUsuario(conn, tx, usuarioId);
            return u != null && u.EsActivo && u.TipoUsuario == 1;
        }

        public static List<string> ObtenerAreasCoordinador(int usuarioId)
        {
            List<string> areas = new List<string>();
            if (usuarioId <= 0)
                return areas;

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                if (!EsquemaDisponible(conn, null))
                    return areas;

                return ObtenerAreasCoordinador(conn, null, usuarioId);
            }
        }

        private static List<string> ObtenerAreasCoordinador(SqlConnection conn, SqlTransaction tx, int usuarioId)
        {
            List<string> areas = new List<string>();
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT c.AreaCodigo
                  FROM dbo.BajaServicioAreaCoordinador c
                  INNER JOIN dbo.Usuario u ON u.usu_secuencial = c.UsuarioCoordinadorId
                  WHERE c.UsuarioCoordinadorId = @usuarioId
                    AND c.Activo = 1
                    AND ISNULL(u.usu_estado, '') = 'A'
                  ORDER BY c.AreaCodigo", conn, tx))
            {
                cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        string area = Convert.ToString(rd["AreaCodigo"] ?? string.Empty).Trim().ToUpperInvariant();
                        if (!string.IsNullOrEmpty(area))
                            areas.Add(area);
                    }
                }
            }
            return areas;
        }

        public static bool EsGerenteGeneralAutorizado(int usuarioId)
        {
            if (usuarioId != GerenteGeneralId)
                return false;

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                return EsGerenteGeneralAutorizado(conn, null, usuarioId);
            }
        }

        private static bool EsGerenteGeneralAutorizado(SqlConnection conn, SqlTransaction tx, int usuarioId)
        {
            if (usuarioId != GerenteGeneralId)
                return false;

            UsuarioInfo u = ObtenerUsuario(conn, tx, usuarioId);
            return u != null && u.EsActivo && u.TipoUsuario == 13;
        }

        public static bool EsAprobadorAutorizado(int usuarioId)
        {
            return EsGerenteGeneralAutorizado(usuarioId) || EsAdministradorExcepcional(usuarioId);
        }

        private static bool EsAprobadorAutorizado(SqlConnection conn, SqlTransaction tx, int usuarioId)
        {
            return EsGerenteGeneralAutorizado(conn, tx, usuarioId) || EsAdministradorExcepcional(conn, tx, usuarioId);
        }

        public static bool EsCoordinadorAutorizado(int usuarioId)
        {
            return EsGerenteGeneralAutorizado(usuarioId);
        }

        private static int? ResolverCoordinadorActivoPorArea(SqlConnection conn, SqlTransaction tx, string areaCodigo)
        {
            string areaNorm = NormalizarAreaHistorica(areaCodigo);
            if (string.IsNullOrEmpty(areaNorm))
                return null;

            // LEGAL y LABORAL no tienen coordinador confirmado y nunca deben redirigirse automáticamente.
            if (string.Equals(areaNorm, "LEGAL", StringComparison.OrdinalIgnoreCase)
                || string.Equals(areaNorm, "LABORAL", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            using (SqlCommand cmd = new SqlCommand(
                @"SELECT TOP (1) c.UsuarioCoordinadorId
                  FROM dbo.BajaServicioAreaCoordinador c
                  INNER JOIN dbo.Usuario u ON u.usu_secuencial = c.UsuarioCoordinadorId
                  WHERE UPPER(LTRIM(RTRIM(c.AreaCodigo))) = @area
                    AND c.Activo = 1
                    AND c.EsPrincipal = 1
                    AND ISNULL(u.usu_estado, '') = 'A'", conn, tx))
            {
                cmd.Parameters.AddWithValue("@area", areaNorm);
                object res = cmd.ExecuteScalar();
                if (res == null || res == DBNull.Value)
                    return null;

                return Convert.ToInt32(res);
            }
        }

        public static ResumenVentaParaBaja ObtenerResumenVenta(int ventaId)
        {
            if (ventaId <= 0)
                return null;

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                return ObtenerResumenVenta(conn, null, ventaId, false);
            }
        }

        public static bool PuedeGestionarVentasBaja(int usuarioId)
        {
            using (var conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                return PuedeGestionarVentasBaja(ObtenerUsuario(conn, null, usuarioId));
            }
        }

        private static bool PuedeGestionarVentasBaja(UsuarioInfo usuario)
        {
            return usuario != null && usuario.EsActivo && (usuario.TipoUsuario == 1 || usuario.TipoUsuario == 13);
        }

        public static DataTable ListarVentasBaja(int usuarioId, string cliente, string proceso, int servicioId,
            DateTime? fechaDesde, DateTime? fechaHasta, int pagina, int tamano, out int total,
            int clienteId, string servicio, bool usarFechaRegistro)
        {
            total = 0;
            var tabla = new DataTable();
            using (var conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                if (!PuedeGestionarVentasBaja(ObtenerUsuario(conn, null, usuarioId)))
                    return tabla;

                string campoFecha = usarFechaRegistro ? "V.fechaRegistro" : "V.fechaVenta";
                using (var cmd = new SqlCommand(@"
                    SELECT V.sec AS VentaId, V.proceso AS Proceso, C.nombreRazonSocial AS Cliente,
                           S.descripcion AS Servicio, V.fechaVenta AS FechaVenta,
                           COUNT(*) OVER() AS Total
                    FROM dbo.GTCLIENTESSERVICIOS V
                    LEFT JOIN dbo.CLIENTES C ON C.codCliente = V.idCliente
                    LEFT JOIN dbo.GTSERVICIOS S ON S.idServicio = V.idServicio
                    WHERE (V.estado = 'ELIMINADO' OR V.estadoEliminado = 'SI')
                      AND ((@clienteId > 0 AND V.idCliente = @clienteId)
                           OR (@clienteId = 0 AND (@cliente = '' OR C.nombreRazonSocial LIKE @patronCliente
                               OR C.numeroIdentificacion LIKE @patronCliente)))
                      AND (@proceso = '' OR V.proceso LIKE @patronProceso)
                      AND (@servicio = 0 OR V.idServicio = @servicio)
                      AND (@nombreServicio = '' OR S.descripcion LIKE @patronServicio)
                      AND (@desde IS NULL OR " + campoFecha + @" >= @desde)
                      AND (@hasta IS NULL OR " + campoFecha + @" < @hasta)
                    ORDER BY V.sec DESC OFFSET @offset ROWS FETCH NEXT @tamano ROWS ONLY", conn))
                {
                    cmd.Parameters.AddWithValue("@clienteId", clienteId);
                    cmd.Parameters.AddWithValue("@cliente", (cliente ?? string.Empty).Trim());
                    cmd.Parameters.AddWithValue("@patronCliente", "%" + (cliente ?? string.Empty).Trim() + "%");
                    cmd.Parameters.AddWithValue("@proceso", (proceso ?? string.Empty).Trim());
                    cmd.Parameters.AddWithValue("@patronProceso", "%" + (proceso ?? string.Empty).Trim() + "%");
                    cmd.Parameters.AddWithValue("@servicio", servicioId);
                    cmd.Parameters.AddWithValue("@nombreServicio", (servicio ?? string.Empty).Trim());
                    cmd.Parameters.AddWithValue("@patronServicio", "%" + (servicio ?? string.Empty).Trim() + "%");
                    cmd.Parameters.Add("@desde", SqlDbType.DateTime).Value = (object)fechaDesde ?? DBNull.Value;
                    cmd.Parameters.Add("@hasta", SqlDbType.DateTime).Value = fechaHasta.HasValue ? (object)fechaHasta.Value.Date.AddDays(1) : DBNull.Value;
                    int limite = Math.Max(1, Math.Min(tamano, 100));
                    cmd.Parameters.AddWithValue("@offset", Math.Max(0, pagina) * limite);
                    cmd.Parameters.AddWithValue("@tamano", limite);
                    using (var adapter = new SqlDataAdapter(cmd))
                        adapter.Fill(tabla);
                    if (tabla.Rows.Count > 0)
                        total = Convert.ToInt32(tabla.Rows[0]["Total"]);
                }
            }
            return tabla;
        }

        public static ResultadoOperacionBaja ReactivarVenta(int ventaId, int usuarioId)
        {
            using (var conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                using (var tx = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        if (!PuedeGestionarVentasBaja(ObtenerUsuario(conn, tx, usuarioId)))
                            return new ResultadoOperacionBaja { Mensaje = "Solo Administrador y Gerencia General pueden reactivar ventas." };
                        if (!EsquemaDisponible(conn, tx))
                            return new ResultadoOperacionBaja { Mensaje = "La estructura de autorización de bajas no está disponible." };

                        int solicitudId = 0;
                        using (var cmd = new SqlCommand(@"SELECT TOP (1) IdSolicitud
                            FROM dbo.BajaServicioSolicitud WITH (UPDLOCK, HOLDLOCK)
                            WHERE VentaId = @venta AND Estado = 'EJECUTADA' ORDER BY IdSolicitud DESC", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@venta", ventaId);
                            object id = cmd.ExecuteScalar();
                            if (id != null) solicitudId = Convert.ToInt32(id);
                        }
                        var venta = ObtenerResumenVenta(conn, tx, ventaId, true);
                        if (venta == null || !EstaVentaDesactivada(venta))
                            return new ResultadoOperacionBaja { Mensaje = "La venta no existe o ya está activa." };

                        string estadoPrevioBaja = null;
                        if (solicitudId > 0)
                        {
                            using (var cmd = new SqlCommand(@"SELECT TOP (1)
                                CASE WHEN Accion = 'ESTADO_PREVIO_BAJA' THEN Comentario END
                                FROM dbo.BajaServicioHistorial
                                WHERE SolicitudId = @solicitud AND Accion IN ('ESTADO_PREVIO_BAJA', 'REACTIVACION')
                                ORDER BY IdHistorial DESC", conn, tx))
                            {
                                cmd.Parameters.AddWithValue("@solicitud", solicitudId);
                                estadoPrevioBaja = Convert.ToString(cmd.ExecuteScalar());
                            }
                        }
                        string estadoAnterior = ResolverEstadoReactivacion(venta, estadoPrevioBaja);
                        if (estadoAnterior == null)
                            return new ResultadoOperacionBaja
                            {
                                Mensaje = "La baja antigua no registró el estado previo de esta venta incompleta. No se puede determinar la bandeja a la que debe volver."
                            };

                        // La baja solo cambia estado y estadoEliminado. El proceso y su asignación definen la bandeja.
                        using (var cmd = new SqlCommand(@"UPDATE dbo.GTCLIENTESSERVICIOS
                            SET estado = @estado, estadoEliminado = 'NO' WHERE sec = @venta", conn, tx))
                        {
                            cmd.Parameters.AddWithValue("@estado", estadoAnterior);
                            cmd.Parameters.AddWithValue("@venta", ventaId);
                            cmd.ExecuteNonQuery();
                        }
                        if (solicitudId > 0)
                            InsertarHistorial(conn, tx, solicitudId, EstadoEjecutada, EstadoEjecutada,
                                "REACTIVACION", usuarioId, "Venta reactivada. Estado restaurado: " + estadoAnterior);
                        NotificacionesAutomaticasService.NotificarReactivacionAnalisis(conn, tx, venta, solicitudId, usuarioId);
                        tx.Commit();
                        return new ResultadoOperacionBaja { Exito = true, Mensaje = "Venta reactivada correctamente." };
                    }
                    catch (Exception ex)
                    {
                        tx.Rollback();
                        return new ResultadoOperacionBaja { Mensaje = "No se pudo reactivar la venta: " + ex.Message };
                    }
                }
            }
        }

        private static string ResolverEstadoReactivacion(ResumenVentaParaBaja venta, string estadoPrevioBaja)
        {
            string estadoActual = (venta.EstadoVenta ?? string.Empty).Trim();
            if (estadoActual.Length > 0 && !string.Equals(estadoActual, "ELIMINADO", StringComparison.OrdinalIgnoreCase))
                return estadoActual;

            if (!string.IsNullOrWhiteSpace(estadoPrevioBaja))
                return estadoPrevioBaja;

            // Los estados comerciales de autorización y contrato no se pueden distinguir a partir de INCOMPLETA.
            return string.Equals((venta.EstadoAprobado ?? string.Empty).Trim(), VentasFlujoService.EstadoIncompleta,
                StringComparison.OrdinalIgnoreCase) ? null : "PROCESADO";
        }

        private static ResumenVentaParaBaja ObtenerResumenVenta(SqlConnection conn, SqlTransaction tx, int ventaId, bool bloquearFila)
        {
            string hint = bloquearFila ? " WITH (UPDLOCK, HOLDLOCK)" : string.Empty;
            string sql =
                @"SELECT v.sec, v.idCliente, c.nombreRazonSocial, c.numeroIdentificacion,
                         v.idServicio, s.descripcion AS servicioNombre, v.proceso,
                         v.lineaServicio, s.linea AS lineaCatalogo,
                         v.estado, v.estadoEliminado, v.estadoAprobado,
                         ISNULL(v.estadoProceso, 0) AS estadoProceso,
                         CASE WHEN EXISTS (SELECT 1 FROM dbo.Usuario u
                             WHERE u.usu_secuencial = v.asignacionUsuario AND u.tipoUsuario IN (4, 10))
                             THEN 1 ELSE 0 END AS tieneAnalistaAsignado,
                         (SELECT COUNT(*) FROM dbo.GTPAGOSERVICIOS p WHERE p.idServicio = v.sec AND ISNULL(p.estado, '') <> 'ELIMINADO') AS cantidadPagos
                  FROM dbo.GTCLIENTESSERVICIOS v" + hint + @"
                  LEFT JOIN dbo.CLIENTES c ON c.codCliente = v.idCliente
                  LEFT JOIN dbo.GTSERVICIOS s ON s.idServicio = v.idServicio
                  WHERE v.sec = @ventaId";

            using (SqlCommand cmd = new SqlCommand(sql, conn, tx))
            {
                cmd.Parameters.AddWithValue("@ventaId", ventaId);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (!rd.Read())
                        return null;

                    string lineaVenta = rd["lineaServicio"] == DBNull.Value ? null : Convert.ToString(rd["lineaServicio"]);
                    string lineaCat = rd["lineaCatalogo"] == DBNull.Value ? null : Convert.ToString(rd["lineaCatalogo"]);

                    return new ResumenVentaParaBaja
                    {
                        VentaId = Convert.ToInt32(rd["sec"]),
                        ClienteId = rd["idCliente"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["idCliente"]),
                        ClienteNombre = Convert.ToString(rd["nombreRazonSocial"] ?? string.Empty),
                        ClienteIdentificacion = Convert.ToString(rd["numeroIdentificacion"] ?? string.Empty),
                        ServicioId = rd["idServicio"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["idServicio"]),
                        ServicioNombre = Convert.ToString(rd["servicioNombre"] ?? string.Empty),
                        Proceso = Convert.ToString(rd["proceso"] ?? string.Empty),
                        LineaServicio = lineaVenta,
                        LineaCatalogo = lineaCat,
                        AreaResuelta = ResolverArea(lineaVenta, lineaCat),
                        EstadoVenta = Convert.ToString(rd["estado"] ?? string.Empty),
                        EstadoEliminado = Convert.ToString(rd["estadoEliminado"] ?? string.Empty),
                        EstadoAprobado = Convert.ToString(rd["estadoAprobado"] ?? string.Empty),
                        EstadoProceso = Convert.ToInt32(rd["estadoProceso"]),
                        TieneAnalistaAsignado = Convert.ToBoolean(rd["tieneAnalistaAsignado"]),
                        CantidadPagos = Convert.ToInt32(rd["cantidadPagos"])
                    };
                }
            }
        }

        private static bool AnalisisEstaTrabajando(ResumenVentaParaBaja venta)
        {
            return venta.TieneAnalistaAsignado
                || string.Equals((venta.EstadoAprobado ?? string.Empty).Trim(), "APROBADO", StringComparison.OrdinalIgnoreCase);
        }

        private const string MensajeBloqueoAnalisis = "No se puede dar de baja la venta porque Análisis ya inició su gestión.";

        private static bool EstaVentaDesactivada(ResumenVentaParaBaja venta)
        {
            if (venta == null)
                return true;

            return string.Equals((venta.EstadoVenta ?? string.Empty).Trim(), "ELIMINADO", StringComparison.OrdinalIgnoreCase)
                || string.Equals((venta.EstadoEliminado ?? string.Empty).Trim(), "SI", StringComparison.OrdinalIgnoreCase);
        }

        public static bool UsuarioPuedeAccederVenta(int ventaId, int usuarioId, string origenPantalla, out string mensajeDenegado)
        {
            mensajeDenegado = string.Empty;
            if (ventaId <= 0 || usuarioId <= 0)
            {
                mensajeDenegado = "Datos de usuario o venta inválidos.";
                return false;
            }

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                return UsuarioPuedeAccederVenta(conn, null, ventaId, usuarioId, origenPantalla, out mensajeDenegado);
            }
        }

        public static bool UsuarioTieneAccesoPantalla(int usuarioId, string urlFragment)
        {
            if (usuarioId <= 0 || string.IsNullOrWhiteSpace(urlFragment))
                return false;

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                return UsuarioTieneAccesoPantalla(conn, null, usuarioId, urlFragment);
            }
        }

        private static bool UsuarioTieneAccesoPantalla(SqlConnection conn, SqlTransaction tx, int usuarioId, string urlFragment)
        {
            UsuarioInfo u = ObtenerUsuario(conn, tx, usuarioId);
            if (u == null || !u.EsActivo)
                return false;

            if (u.TipoUsuario == 1)
                return true;

            using (SqlCommand cmd = new SqlCommand(
                @"WITH Configuracion AS (
                      SELECT CASE WHEN EXISTS (SELECT 1 FROM dbo.MENUACCESO WHERE mac_idUser = @usuarioId)
                                  THEN 1 ELSE 0 END AS TienePermisosUsuario
                  )
                  SELECT CASE WHEN EXISTS (
                      SELECT 1
                      FROM dbo.MENU M
                      CROSS JOIN Configuracion C
                      LEFT JOIN dbo.MENUACCESO A ON A.mac_idmenu = M.id AND A.mac_idUser = @usuarioId
                      LEFT JOIN dbo.PERFILES P ON P.idMenu = M.id AND P.idPerfil = @tipoUsuario
                      WHERE M.url LIKE @patron
                        AND ((C.TienePermisosUsuario = 1 AND A.mac_idmenu IS NOT NULL)
                          OR (C.TienePermisosUsuario = 0 AND P.idMenu IS NOT NULL))
                  ) THEN 1 ELSE 0 END", conn, tx))
            {
                cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
                cmd.Parameters.AddWithValue("@tipoUsuario", u.TipoUsuario);
                cmd.Parameters.AddWithValue("@patron", "%" + urlFragment.Trim() + "%");
                object res = cmd.ExecuteScalar();
                return res != null && Convert.ToInt32(res) == 1;
            }
        }

        private static string RemoverTildes(string texto)
        {
            if (string.IsNullOrEmpty(texto))
                return string.Empty;

            string norm = texto.Normalize(NormalizationForm.FormD);
            StringBuilder sb = new StringBuilder(norm.Length);
            for (int i = 0; i < norm.Length; i++)
            {
                char c = norm[i];
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }

        private static bool UsuarioPuedeAccederVenta(SqlConnection conn, SqlTransaction tx, int ventaId, int usuarioId, string origenPantalla, out string mensajeDenegado)
        {
            mensajeDenegado = string.Empty;
            UsuarioInfo usuario = ObtenerUsuario(conn, tx, usuarioId);
            if (usuario == null || !usuario.EsActivo)
            {
                mensajeDenegado = "Usuario no autenticado o inactivo.";
                return false;
            }

            using (SqlCommand cmd = new SqlCommand(
                @"SELECT v.sec, v.estado, v.estadoEliminado, v.estadoAprobado, ISNULL(v.estadoProceso, 0) AS estadoProceso,
                         v.asignacionUsuario, v.idUser, v.idVendedor1,
                         ISNULL(s.descripcion, '') AS servicioDescripcion,
                         c.idEjecutivoCuenta, c.idVendedor AS clienteIdVendedor,
                         CASE WHEN EXISTS (
                             SELECT 1 FROM dbo.VENDEDOR vd
                             WHERE vd.idUsuario = @usuarioId
                               AND (vd.sec = v.idVendedor1 OR vd.sec = c.idVendedor)
                         ) THEN 1 ELSE 0 END AS esVendedor,
                         CASE WHEN EXISTS (
                             SELECT 1 FROM dbo.GTFLUJOESTADO f
                             WHERE f.idServicioFlujo = v.sec AND f.idReceptor = @usuarioId
                         ) THEN 1 ELSE 0 END AS enFlujo
                  FROM dbo.GTCLIENTESSERVICIOS v
                  LEFT JOIN dbo.CLIENTES c ON c.codCliente = v.idCliente
                  LEFT JOIN dbo.GTSERVICIOS s ON s.idServicio = v.idServicio
                  WHERE v.sec = @ventaId", conn, tx))
            {
                cmd.Parameters.AddWithValue("@ventaId", ventaId);
                cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (!rd.Read())
                    {
                        mensajeDenegado = "La venta seleccionada no existe.";
                        return false;
                    }

                    string estado = Convert.ToString(rd["estado"] ?? string.Empty).Trim().ToUpperInvariant();
                    string estadoElim = Convert.ToString(rd["estadoEliminado"] ?? string.Empty).Trim().ToUpperInvariant();
                    if (estado == "ELIMINADO" || estadoElim == "SI")
                    {
                        mensajeDenegado = "El servicio ya se encuentra desactivado.";
                        return false;
                    }
                    if (estado == "COTIZACION")
                    {
                        mensajeDenegado = "Las cotizaciones no requieren solicitud de baja de servicio vendido.";
                        return false;
                    }

                    int tipo = usuario.TipoUsuario;
                    // EsPerfilGlobal real del CRM: exclusivamente 1 (Administrador), 7 (Administrativo), 13 (Gerencia General).
                    if (tipo == 1 || tipo == 7 || tipo == 13)
                        return true;

                    int asig = rd["asignacionUsuario"] == DBNull.Value ? 0 : Convert.ToInt32(rd["asignacionUsuario"]);
                    int idUserVenta = rd["idUser"] == DBNull.Value ? 0 : Convert.ToInt32(rd["idUser"]);
                    int idVend1 = rd["idVendedor1"] == DBNull.Value ? 0 : Convert.ToInt32(rd["idVendedor1"]);
                    int idEjec = rd["idEjecutivoCuenta"] == DBNull.Value ? 0 : Convert.ToInt32(rd["idEjecutivoCuenta"]);
                    int idVendCli = rd["clienteIdVendedor"] == DBNull.Value ? 0 : Convert.ToInt32(rd["clienteIdVendedor"]);
                    bool esVend = Convert.ToInt32(rd["esVendedor"]) == 1;
                    bool enFlujo = Convert.ToInt32(rd["enFlujo"]) == 1;
                    int estadoProc = Convert.ToInt32(rd["estadoProceso"]);
                    string estadoAprob = Convert.ToString(rd["estadoAprobado"] ?? string.Empty).Trim().ToUpperInvariant();
                    string servDesc = RemoverTildes(Convert.ToString(rd["servicioDescripcion"] ?? string.Empty)).Trim().ToUpperInvariant();

                    if (tipo == 2 || tipo == 3)
                    {
                        if (esVend || idUserVenta == usuarioId || idVend1 == usuarioId || idVendCli == usuarioId || enFlujo)
                            return true;
                    }
                    else if (tipo == 4)
                    {
                        bool esBandejaAnalisis = estadoProc != 1 && estadoProc != 3 && estadoProc != 7 && estadoProc != 10 && estadoProc != 11
                            && servDesc != "FACTURACION ELECTRONICA" && servDesc != "PAQUETE DE FACTURACION" && servDesc != "FIRMA ELECTRONICA"
                            && (estadoAprob == "APROBADO" || estadoAprob.StartsWith("PENDIENTE"));

                        if (esBandejaAnalisis || asig == usuarioId || enFlujo)
                            return true;
                    }
                    else if (tipo == 10)
                    {
                        if (asig == usuarioId)
                            return true;
                    }
                    else if (tipo == 6 || tipo == 16 || tipo == 14)
                    {
                        if (estado == "PROCESADO")
                            return true;
                    }
                    else if (tipo == 5 || tipo == 8)
                    {
                        if (asig == usuarioId || idEjec == usuarioId || enFlujo)
                            return true;
                    }
                    else
                    {
                        if (asig == usuarioId || enFlujo)
                            return true;
                    }

                    mensajeDenegado = "Acceso denegado: el registro seleccionado está fuera de su ámbito autorizado.";
                    return false;
                }
            }
        }

        /// <summary>
        /// Valida si una ruta alternativa (GTVENTAS, GTVENTASEDICION, GTSERVICIOS, inicioCobranzas)
        /// corresponde a una excepción legítima de baja directa (borrador sin pagos o descarte NEGADO).
        /// </summary>
        public static bool ValidarBajaDirectaEnRuta(int ventaId, int usuarioId, string origenRuta, out string mensajeBloqueo)
        {
            mensajeBloqueo = string.Empty;
            if (ventaId <= 0)
            {
                mensajeBloqueo = "Identificador de venta inválido.";
                return false;
            }

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                UsuarioInfo usuario = ObtenerUsuario(conn, null, usuarioId);
                if (usuario == null || !usuario.EsActivo)
                {
                    mensajeBloqueo = "Usuario no autenticado o inactivo.";
                    return false;
                }

                ResumenVentaParaBaja venta = ObtenerResumenVenta(conn, null, ventaId, false);
                if (venta == null)
                {
                    mensajeBloqueo = "La venta seleccionada no existe.";
                    return false;
                }

                string estado = (venta.EstadoVenta ?? string.Empty).Trim().ToUpperInvariant();
                string estadoAprob = (venta.EstadoAprobado ?? string.Empty).Trim().ToUpperInvariant();

                // Excepción 1: Descarte de venta NEGADO en inicioCobranzas.
                if (string.Equals(origenRuta, "inicioCobranzas", StringComparison.OrdinalIgnoreCase)
                    && estadoAprob == "NEGADO")
                {
                    return true;
                }

                // Excepción 2: Borradores COTIZACION o INCOMPLETA, con estadoProceso = 0 y sin pagos.
                bool esBorrador = estado == "COTIZACION" || estadoAprob == "INCOMPLETA" || estado == "INCOMPLETA";
                if (esBorrador && venta.EstadoProceso == 0 && venta.CantidadPagos == 0)
                {
                    return true;
                }

                mensajeBloqueo = "No está autorizado a desactivar directamente un servicio vendido. Debe generar una solicitud de autorización desde el módulo Consultas.";
                return false;
            }
        }

        public static ResultadoOperacionBaja CrearSolicitudBaja(int ventaId, int usuarioSolicitanteId, string motivoSolicitud, string origenPantalla)
        {
            if (ventaId <= 0)
                return new ResultadoOperacionBaja { Exito = false, Mensaje = "Venta inválida." };

            string motivoLimpio = (motivoSolicitud ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(motivoLimpio))
                return new ResultadoOperacionBaja { Exito = false, Mensaje = "Debe ingresar el motivo de la solicitud de desactivación." };

            if (motivoLimpio.Length > 500)
                motivoLimpio = motivoLimpio.Substring(0, 500);

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                if (!EsquemaDisponible(conn, null))
                {
                    return new ResultadoOperacionBaja
                    {
                        Exito = false,
                        Mensaje = "La estructura de autorización de bajas aún no está habilitada en la base de datos."
                    };
                }

                using (SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        UsuarioInfo solicitante = ObtenerUsuario(conn, tx, usuarioSolicitanteId);
                        if (solicitante == null || !solicitante.EsActivo)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "Usuario solicitante inválido o inactivo." };
                        }

                        string msgAcceso;
                        if (!UsuarioPuedeAccederVenta(conn, tx, ventaId, usuarioSolicitanteId, origenPantalla, out msgAcceso))
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = msgAcceso };
                        }

                        ResumenVentaParaBaja venta = ObtenerResumenVenta(conn, tx, ventaId, true);
                        if (venta == null)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "La venta no existe." };
                        }

                        if (EstaVentaDesactivada(venta))
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "El servicio ya se encuentra desactivado." };
                        }

                        if (AnalisisEstaTrabajando(venta))
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = MensajeBloqueoAnalisis };
                        }

                        // Evitar duplicados (pendiente o aprobada sin ejecutar)
                        using (SqlCommand cmdDup = new SqlCommand(
                            @"SELECT TOP (1) S.IdSolicitud, S.Estado, S.UsuarioSolicitanteId,
                                     ISNULL(NULLIF(LTRIM(RTRIM(U.usu_nombre)), ''), 'Asesor #' + CAST(S.UsuarioSolicitanteId AS VARCHAR(20))) AS NombreSolicitante
                              FROM dbo.BajaServicioSolicitud S WITH (UPDLOCK, HOLDLOCK)
                              LEFT JOIN dbo.Usuario U WITH (NOLOCK) ON U.usu_secuencial = S.UsuarioSolicitanteId
                              WHERE S.VentaId = @ventaId
                                AND S.Estado IN ('PENDIENTE_RESPONSABLE', 'PENDIENTE_APROBACION', 'APROBADA')
                              ORDER BY S.IdSolicitud DESC", conn, tx))
                        {
                            cmdDup.Parameters.AddWithValue("@ventaId", ventaId);
                            using (SqlDataReader rd = cmdDup.ExecuteReader())
                            {
                                if (rd.Read())
                                {
                                    int idExistente = Convert.ToInt32(rd["IdSolicitud"]);
                                    string estadoExistente = Convert.ToString(rd["Estado"]);
                                    int solicitanteExistente = Convert.ToInt32(rd["UsuarioSolicitanteId"]);
                                    string nombreSolicitanteExistente = Convert.ToString(rd["NombreSolicitante"]);
                                    tx.Rollback();
                                    string msgDup;
                                    if (solicitanteExistente != usuarioSolicitanteId)
                                    {
                                        msgDup = string.Format("Este servicio ya fue solicitado de baja por otro asesor ({0}, solicitud #{1}, estado: {2}).", nombreSolicitanteExistente, idExistente, estadoExistente);
                                    }
                                    else
                                    {
                                        msgDup = estadoExistente == EstadoAprobada
                                            ? string.Format("Ya existe una solicitud aprobada (#{0}) pendiente de ejecución para esta venta.", idExistente)
                                            : string.Format("Ya existe una solicitud de baja en proceso (#{0}, estado: {1}) para esta venta.", idExistente, estadoExistente);
                                    }
                                    return new ResultadoOperacionBaja
                                    {
                                        Exito = false,
                                        SolicitudId = idExistente,
                                        Estado = estadoExistente,
                                        Mensaje = msgDup
                                    };
                                }
                            }
                        }

                        string areaCodigo = venta.AreaResuelta;
                        int? coordinadorId = usuarioSolicitanteId == GerenteGeneralId ? AdminExcepcionalId : GerenteGeneralId;
                        string estadoInicial = EstadoPendienteAprobacion;

                        int nuevaSolicitudId;
                        using (SqlCommand cmdIns = new SqlCommand(
                            @"INSERT INTO dbo.BajaServicioSolicitud (
                                  VentaId, ClienteId, ServicioId, Proceso, AreaCodigo, LineaServicio,
                                  Estado, UsuarioSolicitanteId, MotivoSolicitud, CoordinadorAsignadoId,
                                  EsAprobacionExcepcional, OrigenPantalla
                              )
                              VALUES (
                                  @VentaId, @ClienteId, @ServicioId, @Proceso, @AreaCodigo, @LineaServicio,
                                  @Estado, @UsuarioSolicitanteId, @MotivoSolicitud, @CoordinadorAsignadoId,
                                  0, @OrigenPantalla
                              );
                              SELECT CAST(SCOPE_IDENTITY() AS INT);", conn, tx))
                        {
                            cmdIns.Parameters.AddWithValue("@VentaId", venta.VentaId);
                            cmdIns.Parameters.AddWithValue("@ClienteId", (object)venta.ClienteId ?? DBNull.Value);
                            cmdIns.Parameters.AddWithValue("@ServicioId", (object)venta.ServicioId ?? DBNull.Value);
                            cmdIns.Parameters.AddWithValue("@Proceso", string.IsNullOrWhiteSpace(venta.Proceso) ? (object)DBNull.Value : venta.Proceso.Trim());
                            cmdIns.Parameters.AddWithValue("@AreaCodigo", areaCodigo.Length > 50 ? areaCodigo.Substring(0, 50) : areaCodigo);
                            string lineaOrig = !string.IsNullOrWhiteSpace(venta.LineaServicio) ? venta.LineaServicio.Trim() : (venta.LineaCatalogo ?? string.Empty).Trim();
                            cmdIns.Parameters.AddWithValue("@LineaServicio", string.IsNullOrEmpty(lineaOrig) ? (object)DBNull.Value : (lineaOrig.Length > 50 ? lineaOrig.Substring(0, 50) : lineaOrig));
                            cmdIns.Parameters.AddWithValue("@Estado", estadoInicial);
                            cmdIns.Parameters.AddWithValue("@UsuarioSolicitanteId", usuarioSolicitanteId);
                            cmdIns.Parameters.AddWithValue("@MotivoSolicitud", motivoLimpio);
                            cmdIns.Parameters.AddWithValue("@CoordinadorAsignadoId", (object)coordinadorId ?? DBNull.Value);
                            cmdIns.Parameters.AddWithValue("@OrigenPantalla", string.IsNullOrWhiteSpace(origenPantalla) ? "VentasConsultas.aspx" : origenPantalla.Trim());

                            nuevaSolicitudId = Convert.ToInt32(cmdIns.ExecuteScalar());
                        }

                        InsertarHistorial(conn, tx, nuevaSolicitudId, null, estadoInicial, "CREACION_SOLICITUD", usuarioSolicitanteId, motivoLimpio);
                        tx.Commit();

                        string mensajeOk = string.Format("Solicitud #{0} generada correctamente y enviada a Gerencia General / Administración para su autorización (área {1}).", nuevaSolicitudId, areaCodigo);

                        return new ResultadoOperacionBaja
                        {
                            Exito = true,
                            SolicitudId = nuevaSolicitudId,
                            Estado = estadoInicial,
                            CoordinadorAsignadoId = coordinadorId,
                            AreaCodigo = areaCodigo,
                            Mensaje = mensajeOk
                        };
                    }
                    catch (Exception ex)
                    {
                        try { tx.Rollback(); } catch { }
                        return new ResultadoOperacionBaja
                        {
                            Exito = false,
                            Mensaje = "No se pudo generar la solicitud de baja: " + ex.Message
                        };
                    }
                }
            }
        }

        public static DataTable ListarSolicitudesParaCoordinador(int usuarioId, string filtroEstado)
        {
            DataTable dt = new DataTable();
            if (usuarioId <= 0)
                return dt;

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                if (!EsquemaDisponible(conn, null))
                    return dt;

                if (!EsAprobadorAutorizado(conn, null, usuarioId))
                    return dt;

                string filtroSql = string.Empty;
                if (!string.IsNullOrWhiteSpace(filtroEstado) && !string.Equals(filtroEstado, "TODAS", StringComparison.OrdinalIgnoreCase))
                {
                    if (string.Equals(filtroEstado, "PENDIENTES", StringComparison.OrdinalIgnoreCase))
                        filtroSql = " AND S.Estado IN ('PENDIENTE_APROBACION', 'PENDIENTE_RESPONSABLE', 'APROBADA')";
                    else
                        filtroSql = " AND S.Estado = @estado";
                }

                string alcanceSql = " AND S.UsuarioSolicitanteId <> @usuarioId";

                string sql =
                    @"SELECT S.IdSolicitud, S.VentaId,
                             COALESCE(NULLIF(LTRIM(RTRIM(S.Proceso)), ''), NULLIF(LTRIM(RTRIM(V.proceso)), ''), 'S/N') AS Proceso,
                             COALESCE(C.nombreRazonSocial, 'Cliente #' + CAST(S.ClienteId AS VARCHAR(20))) AS ClienteNombre,
                             ISNULL(C.numeroIdentificacion, '') AS ClienteIdentificacion,
                             COALESCE(SV.descripcion, 'Servicio #' + CAST(S.ServicioId AS VARCHAR(20))) AS ServicioNombre,
                             S.AreaCodigo, S.LineaServicio,
                             S.UsuarioSolicitanteId,
                             COALESCE(USol.usu_nombre, 'Usuario #' + CAST(S.UsuarioSolicitanteId AS VARCHAR(20))) AS SolicitanteNombre,
                             S.FechaSolicitud, S.MotivoSolicitud, S.Estado,
                             S.CoordinadorAsignadoId, S.EsAprobacionExcepcional,
                             S.UsuarioResolucionId, URes.usu_nombre AS ResolutorNombre,
                             S.FechaResolucion, S.MotivoResolucion, S.FechaEjecucion
                      FROM dbo.BajaServicioSolicitud S
                      LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = S.VentaId
                      LEFT JOIN dbo.CLIENTES C ON C.codCliente = COALESCE(S.ClienteId, V.idCliente)
                      LEFT JOIN dbo.GTSERVICIOS SV ON SV.idServicio = COALESCE(S.ServicioId, V.idServicio)
                      LEFT JOIN dbo.Usuario USol ON USol.usu_secuencial = S.UsuarioSolicitanteId
                      LEFT JOIN dbo.Usuario URes ON URes.usu_secuencial = S.UsuarioResolucionId
                      WHERE 1 = 1" + alcanceSql + filtroSql + @"
                      ORDER BY CASE WHEN S.Estado IN ('PENDIENTE_APROBACION','PENDIENTE_RESPONSABLE','APROBADA') THEN 0 ELSE 1 END,
                               S.FechaSolicitud DESC, S.IdSolicitud DESC";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
                    if (!string.IsNullOrWhiteSpace(filtroEstado)
                        && !string.Equals(filtroEstado, "TODAS", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(filtroEstado, "PENDIENTES", StringComparison.OrdinalIgnoreCase))
                    {
                        cmd.Parameters.AddWithValue("@estado", filtroEstado.Trim().ToUpperInvariant());
                    }

                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            return dt;
        }

        public static DataTable ListarSolicitudesDeUsuario(int usuarioId)
        {
            DataTable dt = new DataTable();
            if (usuarioId <= 0)
                return dt;

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                if (!EsquemaDisponible(conn, null))
                    return dt;

                string sql =
                    @"SELECT TOP (50)
                             S.IdSolicitud, S.VentaId,
                             COALESCE(NULLIF(LTRIM(RTRIM(S.Proceso)), ''), NULLIF(LTRIM(RTRIM(V.proceso)), ''), 'S/N') AS Proceso,
                             COALESCE(C.nombreRazonSocial, 'Cliente #' + CAST(S.ClienteId AS VARCHAR(20))) AS ClienteNombre,
                             COALESCE(SV.descripcion, 'Servicio #' + CAST(S.ServicioId AS VARCHAR(20))) AS ServicioNombre,
                             S.AreaCodigo, S.FechaSolicitud, S.MotivoSolicitud, S.Estado,
                             URes.usu_nombre AS ResolutorNombre, S.FechaResolucion, S.MotivoResolucion
                      FROM dbo.BajaServicioSolicitud S
                      LEFT JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = S.VentaId
                      LEFT JOIN dbo.CLIENTES C ON C.codCliente = COALESCE(S.ClienteId, V.idCliente)
                      LEFT JOIN dbo.GTSERVICIOS SV ON SV.idServicio = COALESCE(S.ServicioId, V.idServicio)
                      LEFT JOIN dbo.Usuario URes ON URes.usu_secuencial = S.UsuarioResolucionId
                      WHERE S.UsuarioSolicitanteId = @usuarioId
                      ORDER BY S.FechaSolicitud DESC, S.IdSolicitud DESC";

                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@usuarioId", usuarioId);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            return dt;
        }

        public static ResultadoOperacionBaja AprobarYEjecutarSolicitud(int solicitudId, int usuarioResolutorId, string comentarioResolucion, bool esExcepcional)
        {
            ResultadoOperacionBaja aprobacion = AprobarSolicitud(solicitudId, usuarioResolutorId, comentarioResolucion, esExcepcional);
            if (!aprobacion.Exito)
                return aprobacion;

            ResultadoOperacionBaja ejecucion = EjecutarBajaAprobada(solicitudId, usuarioResolutorId);
            if (!ejecucion.Exito)
            {
                ejecucion.Mensaje = ejecucion.RequiereReintento
                    ? "La solicitud #" + solicitudId + " fue APROBADA y quedó registrada, pero ocurrió un error al ejecutar la desactivación: "
                      + ejecucion.Mensaje + " Puede reintentar la ejecución de forma segura."
                    : "La solicitud #" + solicitudId + " fue APROBADA y quedó registrada, pero no pudo ejecutarse por una condición de negocio: "
                      + ejecucion.Mensaje + " Resuelva la condición antes de intentar nuevamente.";
            }
            return ejecucion;
        }

        public static ResultadoOperacionBaja AprobarSolicitud(int solicitudId, int usuarioResolutorId, string comentarioResolucion, bool esExcepcional)
        {
            if (solicitudId <= 0)
                return new ResultadoOperacionBaja { Exito = false, Mensaje = "Identificador de solicitud inválido." };

            string comentarioLimpio = (comentarioResolucion ?? string.Empty).Trim();
            if (comentarioLimpio.Length > 500)
                comentarioLimpio = comentarioLimpio.Substring(0, 500);

            if (esExcepcional && string.IsNullOrWhiteSpace(comentarioLimpio))
                return new ResultadoOperacionBaja { Exito = false, Mensaje = "La aprobación excepcional del administrador requiere un motivo obligatorio." };

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                if (!EsquemaDisponible(conn, null))
                    return new ResultadoOperacionBaja { Exito = false, Mensaje = "La estructura de autorización de bajas aún no está habilitada en la base de datos." };

                using (SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        UsuarioInfo resolutor = ObtenerUsuario(conn, tx, usuarioResolutorId);
                        if (resolutor == null || !resolutor.EsActivo)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "Usuario no autenticado o inactivo." };
                        }

                        var sol = LeerSolicitudConBloqueo(conn, tx, solicitudId);
                        if (sol == null)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "La solicitud no existe." };
                        }

                        if (sol.UsuarioSolicitanteId == usuarioResolutorId)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "Un usuario no puede aprobar su propia solicitud." };
                        }

                        if (!EsAprobadorAutorizado(conn, tx, usuarioResolutorId))
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "Acceso denegado: solo Gerencia General (usuario 88) o el administrador autorizado (usuario 54) pueden aprobar solicitudes." };
                        }

                        if (sol.Estado != EstadoPendienteAprobacion && sol.Estado != EstadoPendienteResponsable)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "La solicitud ya fue resuelta (estado actual: " + sol.Estado + ")." };
                        }

                        bool marcaExcepcional = esExcepcional || !sol.CoordinadorAsignadoId.HasValue;
                        if (marcaExcepcional && string.IsNullOrWhiteSpace(comentarioLimpio))
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "Debe ingresar un motivo de resolución para esta aprobación." };
                        }

                        ResumenVentaParaBaja venta = ObtenerResumenVenta(conn, tx, sol.VentaId, true);
                        if (venta == null || EstaVentaDesactivada(venta))
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "La venta asociada ya fue desactivada o no existe." };
                        }

                        if ((sol.ClienteId.HasValue && venta.ClienteId != sol.ClienteId)
                            || (sol.ServicioId.HasValue && venta.ServicioId != sol.ServicioId))
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "La venta cambió de cliente o servicio y no coincide con la solicitud." };
                        }

                        if (AnalisisEstaTrabajando(venta))
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = MensajeBloqueoAnalisis };
                        }

                        using (SqlCommand cmdUpd = new SqlCommand(
                            @"UPDATE dbo.BajaServicioSolicitud
                              SET Estado = 'APROBADA',
                                  EsAprobacionExcepcional = @esExcep,
                                  UsuarioResolucionId = @usuarioId,
                                  FechaResolucion = SYSDATETIME(),
                                  MotivoResolucion = @motivo
                              WHERE IdSolicitud = @id
                                AND Estado IN ('PENDIENTE_APROBACION', 'PENDIENTE_RESPONSABLE')", conn, tx))
                        {
                            cmdUpd.Parameters.AddWithValue("@esExcep", marcaExcepcional ? 1 : 0);
                            cmdUpd.Parameters.AddWithValue("@usuarioId", usuarioResolutorId);
                            cmdUpd.Parameters.AddWithValue("@motivo", string.IsNullOrEmpty(comentarioLimpio) ? (object)DBNull.Value : comentarioLimpio);
                            cmdUpd.Parameters.AddWithValue("@id", solicitudId);
                            if (cmdUpd.ExecuteNonQuery() != 1)
                            {
                                tx.Rollback();
                                return new ResultadoOperacionBaja { Exito = false, Mensaje = "No se pudo actualizar el estado de la solicitud." };
                            }
                        }

                        InsertarHistorial(
                            conn,
                            tx,
                            solicitudId,
                            sol.Estado,
                            EstadoAprobada,
                            marcaExcepcional ? "APROBACION_EXCEPCIONAL" : "APROBACION",
                            usuarioResolutorId,
                            string.IsNullOrEmpty(comentarioLimpio) ? "Solicitud aprobada." : comentarioLimpio);

                        tx.Commit();
                        return new ResultadoOperacionBaja
                        {
                            Exito = true,
                            SolicitudId = solicitudId,
                            Estado = EstadoAprobada,
                            Mensaje = "Solicitud aprobada correctamente."
                        };
                    }
                    catch (Exception ex)
                    {
                        try { tx.Rollback(); } catch { }
                        return new ResultadoOperacionBaja { Exito = false, Mensaje = "Error al aprobar solicitud: " + ex.Message };
                    }
                }
            }
        }

        public static ResultadoOperacionBaja EjecutarBajaAprobada(int solicitudId, int usuarioEjecutorId)
        {
            if (solicitudId <= 0)
                return new ResultadoOperacionBaja { Exito = false, Mensaje = "Identificador de solicitud inválido." };

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                if (!EsquemaDisponible(conn, null))
                    return new ResultadoOperacionBaja { Exito = false, Mensaje = "La estructura de autorización de bajas aún no está habilitada en la base de datos." };

                using (SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        UsuarioInfo ejecutor = ObtenerUsuario(conn, tx, usuarioEjecutorId);
                        if (ejecutor == null || !ejecutor.EsActivo)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "Usuario ejecutor inválido o inactivo." };
                        }

                        var sol = LeerSolicitudConBloqueo(conn, tx, solicitudId);
                        if (sol == null)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "La solicitud no existe." };
                        }

                        if (sol.Estado != EstadoAprobada)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja
                            {
                                Exito = false,
                                Estado = sol.Estado,
                                Mensaje = "No se puede ejecutar la baja porque la solicitud no está en estado APROBADA (estado actual: " + sol.Estado + ")."
                            };
                        }

                        if (!sol.UsuarioResolucionId.HasValue || sol.UsuarioResolucionId.Value == sol.UsuarioSolicitanteId)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "La aprobación de la solicitud no cumple con las reglas de seguridad." };
                        }

                        if (!EsAprobadorAutorizado(conn, tx, usuarioEjecutorId))
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "Acceso denegado: solo Gerencia General (usuario 88) o el administrador autorizado (usuario 54) pueden ejecutar bajas aprobadas." };
                        }

                        ResumenVentaParaBaja venta = ObtenerResumenVenta(conn, tx, sol.VentaId, true);
                        if (venta == null || EstaVentaDesactivada(venta))
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja
                            {
                                Exito = false,
                                Estado = sol.Estado,
                                RequiereReintento = false,
                                Mensaje = "La venta asociada ya fue desactivada o no existe."
                            };
                        }

                        if ((sol.ClienteId.HasValue && venta.ClienteId != sol.ClienteId)
                            || (sol.ServicioId.HasValue && venta.ServicioId != sol.ServicioId))
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja
                            {
                                Exito = false,
                                Estado = sol.Estado,
                                RequiereReintento = false,
                                Mensaje = "La venta ya no coincide con el cliente o servicio de la solicitud."
                            };
                        }

                        if (AnalisisEstaTrabajando(venta))
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja
                            {
                                Exito = false,
                                Estado = sol.Estado,
                                Mensaje = MensajeBloqueoAnalisis
                            };
                        }

                        InsertarHistorial(conn, tx, solicitudId, EstadoAprobada, EstadoAprobada,
                            "ESTADO_PREVIO_BAJA", usuarioEjecutorId, venta.EstadoVenta);

                        using (SqlCommand cmdBaja = new SqlCommand(
                            @"UPDATE dbo.GTCLIENTESSERVICIOS
                              SET estado = 'ELIMINADO', estadoEliminado = 'SI'
                              WHERE sec = @ventaId AND ISNULL(estado, '') <> 'ELIMINADO'", conn, tx))
                        {
                            cmdBaja.Parameters.AddWithValue("@ventaId", sol.VentaId);
                            if (cmdBaja.ExecuteNonQuery() != 1)
                            {
                                tx.Rollback();
                                return new ResultadoOperacionBaja
                                {
                                    Exito = false,
                                    Estado = sol.Estado,
                                    RequiereReintento = false,
                                    Mensaje = "No se pudo actualizar el estado de la venta en GTCLIENTESSERVICIOS."
                                };
                            }
                        }

                        using (SqlCommand cmdSol = new SqlCommand(
                            @"UPDATE dbo.BajaServicioSolicitud
                              SET Estado = 'EJECUTADA',
                                  UsuarioEjecucionId = @usuarioId,
                                  FechaEjecucion = SYSDATETIME()
                              WHERE IdSolicitud = @id AND Estado = 'APROBADA'", conn, tx))
                        {
                            cmdSol.Parameters.AddWithValue("@usuarioId", usuarioEjecutorId);
                            cmdSol.Parameters.AddWithValue("@id", solicitudId);
                            if (cmdSol.ExecuteNonQuery() != 1)
                            {
                                tx.Rollback();
                                return new ResultadoOperacionBaja
                                {
                                    Exito = false,
                                    Estado = sol.Estado,
                                    RequiereReintento = false,
                                    Mensaje = "No se pudo marcar la solicitud como EJECUTADA."
                                };
                            }
                        }

                        InsertarHistorial(conn, tx, solicitudId, EstadoAprobada, EstadoEjecutada, "EJECUCION_BAJA", usuarioEjecutorId, "Baja ejecutada en GTCLIENTESSERVICIOS.");
                        NotificacionesAutomaticasService.NotificarBajaAnalisis(conn, tx, venta, solicitudId, usuarioEjecutorId);
                        tx.Commit();

                        return new ResultadoOperacionBaja
                        {
                            Exito = true,
                            SolicitudId = solicitudId,
                            Estado = EstadoEjecutada,
                            Mensaje = string.Format("Solicitud #{0} aprobada y servicio desactivado correctamente.", solicitudId)
                        };
                    }
                    catch (Exception ex)
                    {
                        try { tx.Rollback(); } catch { }
                        RegistrarErrorEjecucionBestEffort(conn, solicitudId, usuarioEjecutorId, ex.Message);
                        return new ResultadoOperacionBaja
                        {
                            Exito = false,
                            Estado = EstadoAprobada,
                            RequiereReintento = true,
                            Mensaje = ex.Message
                        };
                    }
                }
            }
        }

        public static ResultadoOperacionBaja RechazarSolicitud(int solicitudId, int usuarioResolutorId, string motivoRechazo, bool esExcepcional)
        {
            if (solicitudId <= 0)
                return new ResultadoOperacionBaja { Exito = false, Mensaje = "Identificador de solicitud inválido." };

            string motivoLimpio = (motivoRechazo ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(motivoLimpio))
                return new ResultadoOperacionBaja { Exito = false, Mensaje = "El motivo del rechazo es obligatorio." };

            if (motivoLimpio.Length > 500)
                motivoLimpio = motivoLimpio.Substring(0, 500);

            using (SqlConnection conn = new SqlConnection(ObtenerConnectionString()))
            {
                conn.Open();
                if (!EsquemaDisponible(conn, null))
                    return new ResultadoOperacionBaja { Exito = false, Mensaje = "La estructura de autorización de bajas aún no está habilitada en la base de datos." };

                using (SqlTransaction tx = conn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        UsuarioInfo resolutor = ObtenerUsuario(conn, tx, usuarioResolutorId);
                        if (resolutor == null || !resolutor.EsActivo)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "Usuario no autenticado o inactivo." };
                        }

                        var sol = LeerSolicitudConBloqueo(conn, tx, solicitudId);
                        if (sol == null)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "La solicitud no existe." };
                        }

                        if (sol.UsuarioSolicitanteId == usuarioResolutorId)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "No puede rechazar ni resolver su propia solicitud." };
                        }

                        if (!EsAprobadorAutorizado(conn, tx, usuarioResolutorId))
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "Acceso denegado: solo Gerencia General (usuario 88) o el administrador autorizado (usuario 54) pueden rechazar solicitudes." };
                        }

                        if (sol.Estado != EstadoPendienteAprobacion && sol.Estado != EstadoPendienteResponsable)
                        {
                            tx.Rollback();
                            return new ResultadoOperacionBaja { Exito = false, Mensaje = "La solicitud ya fue resuelta (estado actual: " + sol.Estado + ")." };
                        }

                        using (SqlCommand cmdUpd = new SqlCommand(
                            @"UPDATE dbo.BajaServicioSolicitud
                              SET Estado = 'RECHAZADA',
                                  EsAprobacionExcepcional = 0,
                                  UsuarioResolucionId = @usuarioId,
                                  FechaResolucion = SYSDATETIME(),
                                  MotivoResolucion = @motivo
                              WHERE IdSolicitud = @id
                                AND Estado IN ('PENDIENTE_APROBACION', 'PENDIENTE_RESPONSABLE')", conn, tx))
                        {
                            cmdUpd.Parameters.AddWithValue("@usuarioId", usuarioResolutorId);
                            cmdUpd.Parameters.AddWithValue("@motivo", motivoLimpio);
                            cmdUpd.Parameters.AddWithValue("@id", solicitudId);
                            if (cmdUpd.ExecuteNonQuery() != 1)
                            {
                                tx.Rollback();
                                return new ResultadoOperacionBaja { Exito = false, Mensaje = "No se pudo actualizar el estado de la solicitud." };
                            }
                        }

                        InsertarHistorial(conn, tx, solicitudId, sol.Estado, EstadoRechazada, "RECHAZO", usuarioResolutorId, motivoLimpio);
                        tx.Commit();

                        return new ResultadoOperacionBaja
                        {
                            Exito = true,
                            SolicitudId = solicitudId,
                            Estado = EstadoRechazada,
                            Mensaje = string.Format("Solicitud #{0} rechazada correctamente.", solicitudId)
                        };
                    }
                    catch (Exception ex)
                    {
                        try { tx.Rollback(); } catch { }
                        return new ResultadoOperacionBaja { Exito = false, Mensaje = "Error al rechazar solicitud: " + ex.Message };
                    }
                }
            }
        }

        private sealed class SolicitudRow
        {
            public int IdSolicitud { get; set; }
            public int VentaId { get; set; }
            public int? ClienteId { get; set; }
            public int? ServicioId { get; set; }
            public string AreaCodigo { get; set; }
            public string Estado { get; set; }
            public int UsuarioSolicitanteId { get; set; }
            public int? CoordinadorAsignadoId { get; set; }
            public int? UsuarioResolucionId { get; set; }
            public bool EsAprobacionExcepcional { get; set; }
        }

        private static SolicitudRow LeerSolicitudConBloqueo(SqlConnection conn, SqlTransaction tx, int solicitudId)
        {
            using (SqlCommand cmd = new SqlCommand(
                @"SELECT IdSolicitud, VentaId, ClienteId, ServicioId, AreaCodigo, Estado,
                         UsuarioSolicitanteId, CoordinadorAsignadoId, UsuarioResolucionId, EsAprobacionExcepcional
                  FROM dbo.BajaServicioSolicitud WITH (UPDLOCK, HOLDLOCK)
                  WHERE IdSolicitud = @id", conn, tx))
            {
                cmd.Parameters.AddWithValue("@id", solicitudId);
                using (SqlDataReader rd = cmd.ExecuteReader())
                {
                    if (!rd.Read())
                        return null;

                    return new SolicitudRow
                    {
                        IdSolicitud = Convert.ToInt32(rd["IdSolicitud"]),
                        VentaId = Convert.ToInt32(rd["VentaId"]),
                        ClienteId = rd["ClienteId"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["ClienteId"]),
                        ServicioId = rd["ServicioId"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["ServicioId"]),
                        AreaCodigo = Convert.ToString(rd["AreaCodigo"] ?? string.Empty).Trim(),
                        Estado = Convert.ToString(rd["Estado"] ?? string.Empty).Trim(),
                        UsuarioSolicitanteId = Convert.ToInt32(rd["UsuarioSolicitanteId"]),
                        CoordinadorAsignadoId = rd["CoordinadorAsignadoId"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["CoordinadorAsignadoId"]),
                        UsuarioResolucionId = rd["UsuarioResolucionId"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["UsuarioResolucionId"]),
                        EsAprobacionExcepcional = Convert.ToBoolean(rd["EsAprobacionExcepcional"])
                    };
                }
            }
        }

        private static void InsertarHistorial(SqlConnection conn, SqlTransaction tx, int solicitudId, string estadoOrigen, string estadoDestino, string accion, int usuarioId, string comentario)
        {
            string com = string.IsNullOrWhiteSpace(comentario) ? null : comentario.Trim();
            if (com != null && com.Length > 500)
                com = com.Substring(0, 500);

            using (SqlCommand cmd = new SqlCommand(
                @"INSERT INTO dbo.BajaServicioHistorial (SolicitudId, EstadoOrigen, EstadoDestino, Accion, UsuarioId, Comentario)
                  VALUES (@SolicitudId, @EstadoOrigen, @EstadoDestino, @Accion, @UsuarioId, @Comentario)", conn, tx))
            {
                cmd.Parameters.AddWithValue("@SolicitudId", solicitudId);
                cmd.Parameters.AddWithValue("@EstadoOrigen", string.IsNullOrEmpty(estadoOrigen) ? (object)DBNull.Value : estadoOrigen);
                cmd.Parameters.AddWithValue("@EstadoDestino", estadoDestino);
                cmd.Parameters.AddWithValue("@Accion", accion);
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                cmd.Parameters.AddWithValue("@Comentario", string.IsNullOrEmpty(com) ? (object)DBNull.Value : com);
                cmd.ExecuteNonQuery();
            }
        }

        private static void RegistrarErrorEjecucionBestEffort(SqlConnection conn, int solicitudId, int usuarioId, string error)
        {
            try
            {
                string msg = ("Error de ejecución: " + (error ?? string.Empty)).Trim();
                if (msg.Length > 500)
                    msg = msg.Substring(0, 500);
                InsertarHistorial(conn, null, solicitudId, EstadoAprobada, EstadoAprobada, "ERROR_EJECUCION", usuarioId, msg);
            }
            catch
            {
            }
        }
    }
}
