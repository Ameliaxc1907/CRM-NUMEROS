using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace AspxMvc.GestionTributaria
{
    public class CasoSaldoFavorDto
    {
        public int Id { get; set; }
        public int TareaId { get; set; }
        public int VentaDeclaracionId { get; set; }
        public int MovimientoDeclaracionId { get; set; }
        public int ClienteId { get; set; }
        public string NumeroIdentificacion { get; set; }
        public string NombreCliente { get; set; }
        public string Celular { get; set; }
        public string TipoCliente { get; set; }
        public string NombreServicio { get; set; }
        public string AnioFiscal { get; set; }
        public decimal SaldoFavor { get; set; }
        public string Estado { get; set; } // PENDIENTE, ACEPTADO, RECHAZADO, VENTA_GENERADA
        public DateTime? FechaDecision { get; set; }
        public int? UsuarioDecisionId { get; set; }
        public string UsuarioDecisionNombre { get; set; }
        public string Observaciones { get; set; }
        public int? VentaReclamoId { get; set; }
        public int? OrdenReclamoId { get; set; }
        public bool AlertaEnviada { get; set; }
        public DateTime FechaCreacion { get; set; }

        public bool EsSociedad
        {
            get { return (TipoCliente ?? string.Empty).Trim() == "2"; }
        }

        public string ServicioReclamoSugerido
        {
            get { return EsSociedad ? "RECLAMO DE RENTA EMPRESAS" : "RECLAMO DE RENTA NATURALES"; }
        }

        public int ServicioReclamoSugeridoId
        {
            get { return EsSociedad ? 68 : 69; }
        }

        public bool PuedeGenerarVenta
        {
            get { return Estado == "ACEPTADO" && VentaDeclaracionId > 0 && (!VentaReclamoId.HasValue || VentaReclamoId.Value <= 0); }
        }
    }

    public static class SaldoFavorRentaService
    {
        public const string EstadoPendiente = "PENDIENTE";
        public const string EstadoAceptado = "ACEPTADO";
        public const string EstadoRechazado = "RECHAZADO";
        public const string EstadoVentaGenerada = "VENTA_GENERADA";

        private static string CadenaConexion
        {
            get
            {
                var conn = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
                if (conn != null && !string.IsNullOrWhiteSpace(conn.ConnectionString))
                    return conn.ConnectionString;

                return "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;";
            }
        }

        public static int ResolverServicioReclamoId(int clienteId)
        {
            try
            {
                using (SqlConnection conexion = new SqlConnection(CadenaConexion))
                {
                    conexion.Open();
                    using (SqlCommand cmd = new SqlCommand("SELECT TOP 1 tipo_cliente FROM dbo.CLIENTES WITH (NOLOCK) WHERE codCliente = @cli", conexion))
                    {
                        cmd.Parameters.Add(new SqlParameter("@cli", clienteId));
                        object res = cmd.ExecuteScalar();
                        string tipo = res != null ? res.ToString().Trim() : "1";
                        return tipo == "2" ? 68 : 69;
                    }
                }
            }
            catch
            {
                return 69;
            }
        }

        public static string ResolverServicioReclamoNombre(int clienteId)
        {
            return ResolverServicioReclamoId(clienteId) == 68 ? "RECLAMO DE RENTA EMPRESAS" : "RECLAMO DE RENTA NATURALES";
        }

        internal static void SincronizarDeclaracionFinalizada(int ventaId, int usuarioId)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var movimientos =
                    from venta in db.GTCLIENTESSERVICIOS
                    join servicio in db.GTSERVICIOS on venta.idServicio equals servicio.idServicio
                    join movimiento in db.GTINICIAL on venta.sec equals movimiento.idServicio
                    where venta.sec == ventaId && venta.estadoProceso == 1 && venta.estadoEliminado != "SI"
                        && (venta.idServicio == 58 || servicio.descripcion.Trim().ToUpper() == "DECLARACION RENTA")
                        && movimiento.idCli == venta.idCliente && movimiento.idCli > 0
                        && movimiento.anio > 0 && movimiento.anio <= 9999
                    select movimiento;

                foreach (var movimiento in movimientos.ToList().GroupBy(m => m.anio).Select(g => g.OrderByDescending(m => m.sec).First()))
                {
                    var calculo = new CalculoDeclaracionRenta(movimiento);
                    if (!calculo.TieneSaldoReclamable)
                        continue;

                    int tareaId;
                    string estadoDecision;
                    int responsableId;
                    string responsableNombre;
                    string mensaje;
                    OrdenesDevolucionesService.ObtenerOCrearAlertaServicioCliente(
                        movimiento.sec, movimiento.idCli.Value, movimiento.anio.Value.ToString(CultureInfo.InvariantCulture),
                        calculo.SaldoFavor, usuarioId, out tareaId, out estadoDecision, out responsableId,
                        out responsableNombre, out mensaje);
                }
            }
        }

        public static List<CasoSaldoFavorDto> ObtenerCasos(int? idUsuario, bool esGlobal, bool soloPendientes)
        {
            List<CasoSaldoFavorDto> resultado = new List<CasoSaldoFavorDto>();

            try
            {
                using (SqlConnection conexion = new SqlConnection(CadenaConexion))
                {
                    conexion.Open();

                    // Consultar tareas de saldo a favor registradas
                    const string sql = @"
SELECT 
    T.tar_secuencial,
    T.tar_asunto,
    T.tar_descripcion,
    ISNULL(T.tar_estado, 'Pendiente') AS EstadoTarea,
    T.tar_inicio,
    ISNULL(T.tar_alerta_enviada, 0) AS AlertaEnviada,
    ISNULL(T.usu_asignado, 0) AS ResponsableId,
    ISNULL(U.usu_nombre, '') AS ResponsableNombre
FROM dbo.Tarea T WITH (NOLOCK)
LEFT JOIN dbo.Usuario U WITH (NOLOCK) ON U.usu_secuencial = T.usu_asignado
WHERE CHARINDEX('[RENTA_SALDO_FAVOR', T.tar_descripcion) > 0
  AND ISNULL(T.tar_estado, '') NOT IN ('Eliminado')
ORDER BY T.tar_secuencial DESC;";

                    DataTable tabla = new DataTable();
                    using (SqlDataAdapter da = new SqlDataAdapter(sql, conexion))
                    {
                        da.Fill(tabla);
                    }

                    foreach (DataRow row in tabla.Rows)
                    {
                        int tareaId = Convert.ToInt32(row["tar_secuencial"], CultureInfo.InvariantCulture);
                        string descripcion = Convert.ToString(row["tar_descripcion"], CultureInfo.InvariantCulture);
                        string asunto = Convert.ToString(row["tar_asunto"], CultureInfo.InvariantCulture);
                        string estadoTarea = Convert.ToString(row["EstadoTarea"], CultureInfo.InvariantCulture).Trim();
                        bool alertaEnviada = Convert.ToBoolean(row["AlertaEnviada"], CultureInfo.InvariantCulture);
                        DateTime fechaInicio = row["tar_inicio"] != DBNull.Value ? Convert.ToDateTime(row["tar_inicio"], CultureInfo.InvariantCulture) : DateTime.Now;

                        // Parsear datos estructurados del encabezado [RENTA_SALDO_FAVOR ...]
                        int clienteId = ExtraerEntero(descripcion, @"Cliente:\s*(\d+)");
                        int movId = ExtraerEntero(descripcion, @"Declaracion:\s*(\d+)");
                        int ventaDeclaracionId = ExtraerEntero(descripcion, @"VentaDeclaracion:\s*(\d+)");
                        string anioFiscal = ExtraerTexto(descripcion, @"Ejercicio:\s*([^\s\|\]]+)");
                        decimal saldoFavor = ExtraerDecimal(descripcion, @"Saldo a favor estimado Casilla 869:\s*\$?([\d\.,]+)");

                        if (saldoFavor <= 0m)
                        {
                            saldoFavor = ExtraerDecimal(asunto, @"c869\s*\$?([\d\.,]+)");
                        }

                        if (clienteId <= 0 || string.IsNullOrEmpty(anioFiscal)) continue;

                        // Determinar estado de la decision
                        string estadoDecision = EstadoPendiente;
                        if (estadoTarea.Equals("Rechazada", StringComparison.OrdinalIgnoreCase) || descripcion.Contains("[GESTION: RECHAZA]"))
                        {
                            estadoDecision = EstadoRechazado;
                        }
                        else if (estadoTarea.Equals("Completada", StringComparison.OrdinalIgnoreCase) || descripcion.Contains("[GESTION: VENTA_GENERADA]"))
                        {
                            estadoDecision = EstadoVentaGenerada;
                        }
                        else if (estadoTarea.Equals("Aceptada", StringComparison.OrdinalIgnoreCase) || descripcion.Contains("[GESTION: ACEPTA_PENDIENTE_VENTA]"))
                        {
                            estadoDecision = EstadoAceptado;
                        }

                        // Verificar si ya existe orden o venta generada en GTORDENESDEVOLUCIONES
                        int ordenExistenteId;
                        int ventaExistenteId;
                        string estadoExistente;
                        if (OrdenesDevolucionesService.ExisteOrdenActivaRenta(clienteId, anioFiscal, out ordenExistenteId, out ventaExistenteId, out estadoExistente))
                        {
                            estadoDecision = EstadoVentaGenerada;
                        }

                        if (soloPendientes)
                        {
                            // En pendientes solo se incluyen PENDIENTE y ACEPTADO (aun no generado venta)
                            if (estadoDecision == EstadoRechazado || estadoDecision == EstadoVentaGenerada)
                                continue;
                        }

                        // Consultar datos reales del cliente
                        string nombreCliente = string.Empty;
                        string ruc = string.Empty;
                        string tipoCliente = "1";
                        string celular = string.Empty;
                        using (SqlCommand cmdCli = new SqlCommand("SELECT TOP 1 nombreRazonSocial, numeroIdentificacion, ISNULL(tipo_cliente, '1'), ISNULL(celular, ISNULL(telefonoConvencional, '')) FROM dbo.CLIENTES WITH (NOLOCK) WHERE codCliente = @cli", conexion))
                        {
                            cmdCli.Parameters.Add(new SqlParameter("@cli", clienteId));
                            using (SqlDataReader rdr = cmdCli.ExecuteReader())
                            {
                                if (rdr.Read())
                                {
                                    nombreCliente = rdr.IsDBNull(0) ? "Cliente #" + clienteId : rdr.GetString(0).Trim();
                                    ruc = rdr.IsDBNull(1) ? string.Empty : rdr.GetString(1).Trim();
                                    tipoCliente = rdr.IsDBNull(2) ? "1" : rdr.GetString(2).Trim();
                                    celular = rdr.IsDBNull(3) ? string.Empty : rdr.GetString(3).Trim();
                                }
                            }
                        }

                        // Resolver la venta desde el movimiento registrado en la tarea.
                        if (ventaDeclaracionId <= 0 && movId > 0)
                        {
                            using (SqlCommand cmdVta = new SqlCommand(@"
SELECT TOP 1 CS.sec
FROM dbo.GTINICIAL INI
INNER JOIN dbo.GTCLIENTESSERVICIOS CS ON CS.sec = INI.idServicio AND CS.idCliente = INI.idCli
WHERE INI.sec = @mov AND INI.idCli = @cli AND ISNULL(CS.estadoEliminado, 'NO') <> 'SI'", conexion))
                            {
                                cmdVta.Parameters.Add(new SqlParameter("@cli", clienteId));
                                cmdVta.Parameters.Add(new SqlParameter("@mov", movId));
                                object res = cmdVta.ExecuteScalar();
                                if (res != null && res != DBNull.Value)
                                    ventaDeclaracionId = Convert.ToInt32(res, CultureInfo.InvariantCulture);
                            }
                        }

                        CasoSaldoFavorDto dto = new CasoSaldoFavorDto
                        {
                            Id = tareaId,
                            TareaId = tareaId,
                            VentaDeclaracionId = ventaDeclaracionId,
                            MovimientoDeclaracionId = movId,
                            ClienteId = clienteId,
                            NumeroIdentificacion = ruc,
                            NombreCliente = nombreCliente,
                            Celular = celular,
                            TipoCliente = tipoCliente,
                            NombreServicio = "Declaración Renta",
                            AnioFiscal = anioFiscal,
                            SaldoFavor = saldoFavor,
                            Estado = estadoDecision,
                            FechaDecision = null,
                            UsuarioDecisionId = row["ResponsableId"] != DBNull.Value ? Convert.ToInt32(row["ResponsableId"]) : (int?)null,
                            UsuarioDecisionNombre = Convert.ToString(row["ResponsableNombre"]),
                            Observaciones = string.Empty,
                            VentaReclamoId = ventaExistenteId > 0 ? (int?)ventaExistenteId : null,
                            OrdenReclamoId = ordenExistenteId > 0 ? (int?)ordenExistenteId : null,
                            AlertaEnviada = alertaEnviada,
                            FechaCreacion = fechaInicio
                        };

                        resultado.Add(dto);
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("ObtenerCasos SaldoFavor error: " + ex.Message);
            }

            return resultado;
        }

        public static int ObtenerContadorPendientes(int? idUsuario, bool esGlobal)
        {
            var casos = ObtenerCasos(idUsuario, esGlobal, soloPendientes: true);
            // Solo aquellos con saldo > 0 y pendientes o aceptados sin venta
            return casos.Count(c => c.SaldoFavor > 0 && (c.Estado == EstadoPendiente || c.Estado == EstadoAceptado));
        }

        public static int ObtenerNuevosCasosSinAlerta(int? idUsuario, bool esGlobal)
        {
            var casos = ObtenerCasos(idUsuario, esGlobal, soloPendientes: true);
            return casos.Count(c => !c.AlertaEnviada && c.Estado == EstadoPendiente && c.SaldoFavor > 0);
        }

        public static void MarcarAlertasComoEnviadas(int? idUsuario, bool esGlobal)
        {
            try
            {
                using (SqlConnection conexion = new SqlConnection(CadenaConexion))
                {
                    conexion.Open();
                    using (SqlCommand cmd = new SqlCommand(@"
UPDATE dbo.Tarea
SET tar_alerta_enviada = 1
WHERE CHARINDEX('[RENTA_SALDO_FAVOR', tar_descripcion) > 0
  AND ISNULL(tar_alerta_enviada, 0) = 0;", conexion))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("MarcarAlertasComoEnviadas error: " + ex.Message);
            }
        }

        public static bool RegistrarAceptacionCliente(int tareaId, int usuarioId, string observaciones, out string mensaje)
        {
            mensaje = string.Empty;
            if (tareaId <= 0)
            {
                mensaje = "Identificador de caso no válido.";
                return false;
            }

            try
            {
                string nombreUsuario = "Usuario #" + usuarioId;
                using (SqlConnection conexion = new SqlConnection(CadenaConexion))
                {
                    conexion.Open();
                    using (SqlCommand cmdU = new SqlCommand("SELECT TOP 1 usu_nombre FROM dbo.Usuario WITH (NOLOCK) WHERE usu_secuencial = @u", conexion))
                    {
                        cmdU.Parameters.Add(new SqlParameter("@u", usuarioId));
                        object u = cmdU.ExecuteScalar();
                        if (u != null && u != DBNull.Value) nombreUsuario = u.ToString().Trim();
                    }

                    string apendice = string.Format(CultureInfo.InvariantCulture,
                        " | [GESTION: ACEPTA_PENDIENTE_VENTA] Cliente aceptó tramitar reclamo. Responsable: {0} ({1}). Obs: {2}",
                        nombreUsuario, DateTime.Now.ToString("dd/MM/yyyy HH:mm"), string.IsNullOrWhiteSpace(observaciones) ? "Sin observaciones" : observaciones.Trim());

                    using (SqlCommand cmdUpd = new SqlCommand(@"
UPDATE dbo.Tarea
SET tar_estado = 'Aceptada',
    tar_descripcion = ISNULL(tar_descripcion, '') + @apendice
WHERE tar_secuencial = @tid;", conexion))
                    {
                        cmdUpd.Parameters.Add(new SqlParameter("@apendice", SqlDbType.VarChar, -1) { Value = apendice });
                        cmdUpd.Parameters.Add(new SqlParameter("@tid", SqlDbType.Int) { Value = tareaId });
                        cmdUpd.ExecuteNonQuery();
                    }
                }

                mensaje = "Aceptación del cliente registrada exitosamente. Ya puede presionar 'Generar venta'.";
                return true;
            }
            catch (Exception ex)
            {
                mensaje = "Error al registrar la aceptación: " + ex.Message;
                return false;
            }
        }

        public static bool RegistrarRechazoCliente(int tareaId, int usuarioId, string observaciones, out string mensaje)
        {
            mensaje = string.Empty;
            if (tareaId <= 0)
            {
                mensaje = "Identificador de caso no válido.";
                return false;
            }

            try
            {
                string nombreUsuario = "Usuario #" + usuarioId;
                using (SqlConnection conexion = new SqlConnection(CadenaConexion))
                {
                    conexion.Open();
                    using (SqlCommand cmdU = new SqlCommand("SELECT TOP 1 usu_nombre FROM dbo.Usuario WITH (NOLOCK) WHERE usu_secuencial = @u", conexion))
                    {
                        cmdU.Parameters.Add(new SqlParameter("@u", usuarioId));
                        object u = cmdU.ExecuteScalar();
                        if (u != null && u != DBNull.Value) nombreUsuario = u.ToString().Trim();
                    }

                    string apendice = string.Format(CultureInfo.InvariantCulture,
                        " | [GESTION: RECHAZA] Cliente rechazó iniciar reclamo de devolución. Responsable: {0} ({1}). Obs: {2}",
                        nombreUsuario, DateTime.Now.ToString("dd/MM/yyyy HH:mm"), string.IsNullOrWhiteSpace(observaciones) ? "Sin observaciones" : observaciones.Trim());

                    using (SqlCommand cmdUpd = new SqlCommand(@"
UPDATE dbo.Tarea
SET tar_estado = 'Rechazada',
    tar_descripcion = ISNULL(tar_descripcion, '') + @apendice
WHERE tar_secuencial = @tid;", conexion))
                    {
                        cmdUpd.Parameters.Add(new SqlParameter("@apendice", SqlDbType.VarChar, -1) { Value = apendice });
                        cmdUpd.Parameters.Add(new SqlParameter("@tid", SqlDbType.Int) { Value = tareaId });
                        cmdUpd.ExecuteNonQuery();
                    }
                }

                mensaje = "Decisión registrada: Cliente no aceptó. El caso ha sido retirado de los pendientes y conservado en el historial.";
                return true;
            }
            catch (Exception ex)
            {
                mensaje = "Error al registrar rechazo: " + ex.Message;
                return false;
            }
        }

        internal static void RegistrarVentaGenerada(int movimientoId, int nuevaVentaId, int usuarioId)
        {
            using (SqlConnection conexion = new SqlConnection(CadenaConexion))
            {
                conexion.Open();
                using (var transaccion = conexion.BeginTransaction())
                using (var cmd = new SqlCommand(@"
DECLARE @ordenId int, @origenId int, @clienteId int, @anio int;
SELECT TOP (1) @ordenId = O.Id, @origenId = INI.idServicio, @clienteId = INI.idCli, @anio = INI.anio
FROM dbo.GTINICIAL INI
INNER JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = @ventaId AND V.idCliente = INI.idCli
    AND V.anio = CONVERT(varchar(10), INI.anio)
INNER JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId = V.sec
WHERE INI.sec = @movimientoId
ORDER BY O.Id DESC;

IF @ordenId IS NULL OR ISNULL(@origenId, 0) <= 0
    THROW 51302, 'No se encontró la orden de reclamo correspondiente a la declaración de origen.', 1;

UPDATE dbo.GTCLIENTESSERVICIOS
SET CotizacionOrigenId = @origenId,
    Especificaciones = ISNULL(Especificaciones, '') + ' [Origen Renta #' + CONVERT(varchar(10), @origenId) + ']'
WHERE sec = @ventaId AND ISNULL(CotizacionOrigenId, 0) = 0;

IF NOT EXISTS (SELECT 1 FROM dbo.GTCLIENTESSERVICIOS WHERE sec = @ventaId AND CotizacionOrigenId = @origenId)
    THROW 51302, 'La venta de reclamo ya tiene otro origen registrado.', 1;

DECLARE @patron varchar(200) = CONCAT('[RENTA_SALDO_FAVOR | Cliente: ', @clienteId, ' | Ejercicio: ', @anio, ' |');
UPDATE dbo.Tarea
SET tar_estado = 'Completada',
    tar_descripcion = CONCAT(tar_descripcion, ' | [GESTION: VENTA_GENERADA] Venta #', @ventaId,
        ' y Orden #', @ordenId, ' registradas por Usuario #', @usuarioId, ' el ', CONVERT(varchar(16), GETDATE(), 120), '.')
WHERE CHARINDEX(@patron, tar_descripcion) > 0
    AND ISNULL(tar_estado, '') NOT IN ('Completada', 'Rechazada', 'Eliminado');", conexion, transaccion))
                {
                    cmd.Parameters.Add(new SqlParameter("@movimientoId", SqlDbType.Int) { Value = movimientoId });
                    cmd.Parameters.Add(new SqlParameter("@ventaId", SqlDbType.Int) { Value = nuevaVentaId });
                    cmd.Parameters.Add(new SqlParameter("@usuarioId", SqlDbType.Int) { Value = usuarioId });
                    cmd.ExecuteNonQuery();
                    transaccion.Commit();
                }
            }
        }

        private static int ExtraerEntero(string texto, string patron)
        {
            if (string.IsNullOrEmpty(texto)) return 0;
            var match = Regex.Match(texto, patron, RegexOptions.IgnoreCase);
            if (match.Success && match.Groups.Count > 1)
            {
                int val;
                if (int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out val))
                    return val;
            }
            return 0;
        }

        private static string ExtraerTexto(string texto, string patron)
        {
            if (string.IsNullOrEmpty(texto)) return string.Empty;
            var match = Regex.Match(texto, patron, RegexOptions.IgnoreCase);
            return match.Success && match.Groups.Count > 1 ? match.Groups[1].Value.Trim() : string.Empty;
        }

        private static decimal ExtraerDecimal(string texto, string patron)
        {
            if (string.IsNullOrEmpty(texto)) return 0m;
            var match = Regex.Match(texto, patron, RegexOptions.IgnoreCase);
            if (match.Success && match.Groups.Count > 1)
            {
                return new Clases.valida().validaNum(match.Groups[1].Value);
            }
            return 0m;
        }
    }
}
