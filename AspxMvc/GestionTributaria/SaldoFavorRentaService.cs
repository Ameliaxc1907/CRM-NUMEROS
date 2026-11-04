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
            get { return Estado == "ACEPTADO" && (!VentaReclamoId.HasValue || VentaReclamoId.Value <= 0); }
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

        public static decimal CalcularCasilla869SaldoFavor(int idMovimiento, out decimal impuestoCausado, out decimal impuestoPagar)
        {
            impuestoCausado = 0m;
            impuestoPagar = 0m;
            if (idMovimiento <= 0) return 0m;

            try
            {
                int anio = 0;
                int idCli = 0;
                int regimen = 1;

                using (SqlConnection conexion = new SqlConnection(CadenaConexion))
                {
                    conexion.Open();
                    using (SqlCommand cmdIni = new SqlCommand("SELECT anio, idCli, ISNULL(regimen, 1) FROM dbo.GTINICIAL WITH (NOLOCK) WHERE sec = @mov", conexion))
                    {
                        cmdIni.Parameters.Add(new SqlParameter("@mov", idMovimiento));
                        using (SqlDataReader rdr = cmdIni.ExecuteReader())
                        {
                            if (rdr.Read())
                            {
                                if (!rdr.IsDBNull(0)) anio = Convert.ToInt32(rdr[0]);
                                if (!rdr.IsDBNull(1)) idCli = Convert.ToInt32(rdr[1]);
                                if (!rdr.IsDBNull(2)) regimen = Convert.ToInt32(rdr[2]);
                            }
                        }
                    }

                    if (anio <= 0 || idCli <= 0) return 0m;

                    DateTime fecInicial = new DateTime(anio, 1, 1, 0, 0, 0);
                    DateTime fecFinal = new DateTime(anio, 12, 31, 23, 59, 59);

                    decimal c856 = 0m;
                    decimal c866 = 0m;

                    using (SqlCommand cmdRete = new SqlCommand(@"
SELECT 
    ISNULL(SUM(CASE WHEN tipoIngresoAsociado = 1 THEN valorRetRenta ELSE 0 END), 0) AS RetGeneral,
    ISNULL(SUM(CASE WHEN tipoIngresoAsociado = 9 THEN valorRetRenta ELSE 0 END), 0) AS RetRimpe
FROM dbo.GTINGRESORETE WITH (NOLOCK)
WHERE idCliente = @cli AND fechaEmision >= @fecIni AND fechaEmision <= @fecFin
  AND estado = 1;", conexion))
                    {
                        cmdRete.Parameters.Add(new SqlParameter("@cli", idCli));
                        cmdRete.Parameters.Add(new SqlParameter("@fecIni", fecInicial));
                        cmdRete.Parameters.Add(new SqlParameter("@fecFin", fecFinal));

                        using (SqlDataReader rdr = cmdRete.ExecuteReader())
                        {
                            if (rdr.Read())
                            {
                                c856 = rdr.IsDBNull(0) ? 0m : Convert.ToDecimal(rdr[0]);
                                c866 = rdr.IsDBNull(1) ? 0m : Convert.ToDecimal(rdr[1]);
                            }
                        }
                    }

                    decimal saldoFavor = (regimen == 1) ? (c856 + c866) : c856;
                    impuestoCausado = 0m;
                    impuestoPagar = 0m;
                    return saldoFavor;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("CalcularCasilla869SaldoFavor error: " + ex.Message);
                return 0m;
            }
        }

        public static void SincronizarDeclaracionesFinalizadas()
        {
            try
            {
                using (SqlConnection conexion = new SqlConnection(CadenaConexion))
                {
                    conexion.Open();

                    // Buscar declaraciones de renta finalizadas
                    const string sqlDeclaraciones = @"
SELECT 
    CS.sec AS VentaId,
    CS.idCliente AS ClienteId,
    ISNULL(C.nombreRazonSocial, '') AS ClienteNombre,
    ISNULL(C.numeroIdentificacion, '') AS Ruc,
    ISNULL(C.idEjecutivoCuenta, 0) AS EjecutivoId,
    COALESCE(NULLIF(LTRIM(RTRIM(CS.anio)), ''), CAST(YEAR(CS.fechaVenta) AS VARCHAR(10)), '') AS AnioFiscal,
    INI.sec AS MovimientoId
FROM dbo.GTCLIENTESSERVICIOS CS WITH (NOLOCK)
INNER JOIN dbo.CLIENTES C WITH (NOLOCK) ON C.codCliente = CS.idCliente
INNER JOIN dbo.GTSERVICIOS S WITH (NOLOCK) ON S.idServicio = CS.idServicio
LEFT JOIN dbo.GTINICIAL INI WITH (NOLOCK) ON INI.idServicio = CS.sec
WHERE (CS.idServicio = 58 OR UPPER(LTRIM(RTRIM(S.descripcion))) = 'DECLARACION RENTA')
  AND CS.estadoProceso = 1
  AND ISNULL(CS.estadoEliminado, 'NO') <> 'SI';";

                    DataTable tablaDeclaraciones = new DataTable();
                    using (SqlDataAdapter da = new SqlDataAdapter(sqlDeclaraciones, conexion))
                    {
                        da.Fill(tablaDeclaraciones);
                    }

                    foreach (DataRow row in tablaDeclaraciones.Rows)
                    {
                        int ventaId = Convert.ToInt32(row["VentaId"], CultureInfo.InvariantCulture);
                        int clienteId = Convert.ToInt32(row["ClienteId"], CultureInfo.InvariantCulture);
                        int movId = row["MovimientoId"] != DBNull.Value ? Convert.ToInt32(row["MovimientoId"], CultureInfo.InvariantCulture) : 0;
                        string anioFiscal = Convert.ToString(row["AnioFiscal"], CultureInfo.InvariantCulture).Trim();

                        if (clienteId <= 0 || string.IsNullOrEmpty(anioFiscal)) continue;

                        // Verificar si ya existe tarea o gestion para este caso
                        string patron1 = string.Format(CultureInfo.InvariantCulture, "[RENTA_SALDO_FAVOR | Cliente: {0} | Ejercicio: {1}", clienteId, anioFiscal);
                        string patron2 = string.Format(CultureInfo.InvariantCulture, "VentaDeclaracion: {0}", ventaId);

                        bool yaExiste = false;
                        using (SqlCommand cmdCheck = new SqlCommand(@"
SELECT TOP 1 1 FROM dbo.Tarea WITH (NOLOCK)
WHERE (CHARINDEX(@p1, tar_descripcion) > 0 OR CHARINDEX(@p2, tar_descripcion) > 0)", conexion))
                        {
                            cmdCheck.Parameters.Add(new SqlParameter("@p1", patron1));
                            cmdCheck.Parameters.Add(new SqlParameter("@p2", patron2));
                            object res = cmdCheck.ExecuteScalar();
                            yaExiste = res != null && res != DBNull.Value;
                        }

                        if (yaExiste) continue;

                        decimal impCausado = 0m;
                        decimal impPagar = 0m;
                        decimal saldoFavor = movId > 0 ? CalcularCasilla869SaldoFavor(movId, out impCausado, out impPagar) : 0m;

                        // Validacion estricta: saldo mayor que cero y sin impuestos a pagar
                        if (saldoFavor > 0m && impCausado == 0m && impPagar == 0m)
                        {
                            int tareaId;
                            string estadoDecision;
                            int respId;
                            string respNom;
                            string msg;
                            OrdenesDevolucionesService.ObtenerOCrearAlertaServicioCliente(
                                movId, clienteId, anioFiscal, saldoFavor, 1,
                                out tareaId, out estadoDecision, out respId, out respNom, out msg);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceWarning("SincronizarDeclaracionesFinalizadas error: " + ex.Message);
            }
        }

        public static List<CasoSaldoFavorDto> ObtenerCasos(int? idUsuario, bool esGlobal, bool soloPendientes)
        {
            // Sincronizar en cada consulta para asegurar datos al dia
            SincronizarDeclaracionesFinalizadas();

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

                        // Si no tenemos VentaDeclaracionId, resolverla desde GTCLIENTESSERVICIOS
                        if (ventaDeclaracionId <= 0)
                        {
                            using (SqlCommand cmdVta = new SqlCommand(@"
SELECT TOP 1 CS.sec FROM dbo.GTCLIENTESSERVICIOS CS WITH (NOLOCK)
WHERE CS.idCliente = @cli AND CS.idServicio = 58
  AND (CS.anio = @anio OR @anio = '')
ORDER BY CS.sec DESC", conexion))
                            {
                                cmdVta.Parameters.Add(new SqlParameter("@cli", clienteId));
                                cmdVta.Parameters.Add(new SqlParameter("@anio", anioFiscal));
                                object res = cmdVta.ExecuteScalar();
                                if (res != null && res != DBNull.Value)
                                    ventaDeclaracionId = Convert.ToInt32(res, CultureInfo.InvariantCulture);
                            }
                        }

                        // Si saldoFavor aun es cero, calcularlo
                        if (saldoFavor <= 0m && movId > 0)
                        {
                            decimal impCausado = 0m;
                            decimal impPagar = 0m;
                            saldoFavor = CalcularCasilla869SaldoFavor(movId, out impCausado, out impPagar);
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

        public static bool RegistrarVentaGenerada(int ventaDeclaracionId, int nuevaVentaId, int nuevaOrdenId, int usuarioId, out string mensaje)
        {
            mensaje = string.Empty;
            if (nuevaVentaId <= 0)
            {
                mensaje = "Identificador de venta generado no válido.";
                return false;
            }

            try
            {
                using (SqlConnection conexion = new SqlConnection(CadenaConexion))
                {
                    conexion.Open();

                    // Buscar tarea asociada a la venta de declaracion o al cliente y anio
                    string apendice = string.Format(CultureInfo.InvariantCulture,
                        " | [GESTION: VENTA_GENERADA] Venta #{0} y Orden #{1} generadas por Usuario #{2} el {3}.",
                        nuevaVentaId, nuevaOrdenId, usuarioId, DateTime.Now.ToString("dd/MM/yyyy HH:mm"));

                    using (SqlCommand cmdUpd = new SqlCommand(@"
UPDATE dbo.Tarea
SET tar_estado = 'Completada',
    tar_descripcion = tar_descripcion + @apendice
WHERE tar_descripcion LIKE @patron
  AND ISNULL(tar_estado, '') NOT IN ('Completada', 'Rechazada');", conexion))
                    {
                        cmdUpd.Parameters.Add(new SqlParameter("@apendice", SqlDbType.VarChar, -1) { Value = apendice });
                        cmdUpd.Parameters.Add(new SqlParameter("@patron", "%VentaDeclaracion: " + ventaDeclaracionId + "%"));
                        cmdUpd.ExecuteNonQuery();
                    }

                    // Trazabilidad en GTCLIENTESSERVICIOS (asociar la nueva venta con la declaracion de origen)
                    if (ventaDeclaracionId > 0)
                    {
                        using (SqlCommand cmdRel = new SqlCommand(@"
UPDATE dbo.GTCLIENTESSERVICIOS
SET CotizacionOrigenId = @origenId,
    Especificaciones = ISNULL(Especificaciones, '') + ' [Origen Renta #' + CAST(@origenId AS VARCHAR) + ']'
WHERE sec = @nuevaVentaId AND (CotizacionOrigenId IS NULL OR CotizacionOrigenId = 0);", conexion))
                        {
                            cmdRel.Parameters.Add(new SqlParameter("@origenId", ventaDeclaracionId));
                            cmdRel.Parameters.Add(new SqlParameter("@nuevaVentaId", nuevaVentaId));
                            cmdRel.ExecuteNonQuery();
                        }
                    }
                }

                mensaje = string.Format("Venta de Reclamo #{0} y Orden #{1} vinculadas exitosamente.", nuevaVentaId, nuevaOrdenId);
                return true;
            }
            catch (Exception ex)
            {
                mensaje = "Error al vincular venta: " + ex.Message;
                return false;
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
                string raw = match.Groups[1].Value.Trim().Replace(" ", "").Replace(",", ".");
                if (match.Groups[1].Value.Contains(",") && match.Groups[1].Value.Contains("."))
                {
                    raw = match.Groups[1].Value.Trim().Replace(".", "").Replace(",", ".");
                }
                decimal val;
                if (decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out val))
                    return val;
            }
            return 0m;
        }
    }
}
