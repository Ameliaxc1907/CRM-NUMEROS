using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Text;

namespace AspxMvc.Clases
{
    public static class Administrativo_DataAccess
    {
        private static string GetConnectionString()
        {
            string connName = "TFacturacionConnectionString1";
            if (ConfigurationManager.ConnectionStrings[connName] != null)
                return ConfigurationManager.ConnectionStrings[connName].ConnectionString;

            if (ConfigurationManager.ConnectionStrings["DefaultConnection"] != null)
                return ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString;

            throw new Exception("No se encontró la cadena de conexión para Administrativo.");
        }

        private static string ObtenerNombreUsuarioSql(string alias)
        {
            return "ISNULL(NULLIF(LTRIM(RTRIM(ISNULL(" + alias + ".Apellidos, '') + ' ' + ISNULL(" + alias + ".Nombres, ''))), ''), " + alias + ".usu_nombre)";
        }

        private static string ObtenerNombreDiaSql(string campoFecha)
        {
            return @"
                CASE ((DATEDIFF(DAY, '19000101', " + campoFecha + @") % 7) + 1)
                    WHEN 1 THEN 'Lunes'
                    WHEN 2 THEN 'Martes'
                    WHEN 3 THEN 'Miercoles'
                    WHEN 4 THEN 'Jueves'
                    WHEN 5 THEN 'Viernes'
                    WHEN 6 THEN 'Sabado'
                    WHEN 7 THEN 'Domingo'
                END";
        }

        private static void RegistrarAuditoria(int usuarioId, string accion, string motivo, int? aprobadorId, SqlConnection conn, SqlTransaction trans)
        {
            const string query = @"
                IF OBJECT_ID('dbo.Asistencia_Auditoria', 'U') IS NOT NULL
                BEGIN
                    INSERT INTO Asistencia_Auditoria (UsuarioId, FechaHora, AccionRealizada, Motivo, AprobadorId)
                    VALUES (@UsuarioId, GETDATE(), @Accion, @Motivo, @AprobadorId)
                END";

            using (SqlCommand cmd = new SqlCommand(query, conn, trans))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                cmd.Parameters.AddWithValue("@Accion", accion);
                cmd.Parameters.AddWithValue("@Motivo", (object)motivo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@AprobadorId", (object)aprobadorId ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }

        public static DataTable ObtenerFichaPersonal(int usuarioId)
        {
            string query = @"
                SELECT
                    U.usu_secuencial,
                    " + ObtenerNombreUsuarioSql("U") + @" AS NombreCompleto,
                    U.usu_userName,
                    ISNULL(NULLIF(U.usu_email, ''), U.email) AS CorreoPersonal,
                    F.Area,
                    F.Cargo,
                    F.JefeInmediato,
                    F.CorreoCorporativo,
                    F.Telefono,
                    F.Celular,
                    F.TipoContrato,
                    F.FechaIngreso,
                    F.Observaciones,
                    C.Sueldo,
                    ISNULL((SELECT COUNT(1) FROM Asistencia_Horarios H WHERE H.UsuarioId = U.usu_secuencial), 0) AS HorariosConfigurados,
                    ISNULL((SELECT COUNT(1) FROM Administrativo_Vacaciones V WHERE V.UsuarioId = U.usu_secuencial), 0) AS TotalVacaciones,
                    ISNULL((SELECT COUNT(1) FROM Administrativo_Vestimenta VE WHERE VE.UsuarioId = U.usu_secuencial), 0) AS TotalVestimenta,
                    ISNULL((SELECT COUNT(1) FROM Administrativo_Multas M WHERE M.UsuarioId = U.usu_secuencial), 0) AS TotalMultas,
                    ISNULL((SELECT SUM(M.Valor) FROM Administrativo_Multas M WHERE M.UsuarioId = U.usu_secuencial), 0) AS ValorMultas
                FROM Usuario U
                LEFT JOIN Administrativo_FichaPersonal F ON F.UsuarioId = U.usu_secuencial
                LEFT JOIN Asistencia_ConfiguracionUsuario C ON C.UsuarioId = U.usu_secuencial
                WHERE U.usu_secuencial = @UsuarioId";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static bool GuardarFichaPersonal(
            int usuarioId,
            string area,
            string cargo,
            string jefeInmediato,
            string correoCorporativo,
            string telefono,
            string celular,
            string tipoContrato,
            DateTime? fechaIngreso,
            string observaciones,
            int actualizadoPorId)
        {
            const string checkQuery = "SELECT COUNT(1) FROM Administrativo_FichaPersonal WHERE UsuarioId = @UsuarioId";
            const string insertQuery = @"
                INSERT INTO Administrativo_FichaPersonal
                (UsuarioId, Area, Cargo, JefeInmediato, CorreoCorporativo, Telefono, Celular, TipoContrato, FechaIngreso, Observaciones, ActualizadoPorId, FechaActualizacion)
                VALUES
                (@UsuarioId, @Area, @Cargo, @JefeInmediato, @CorreoCorporativo, @Telefono, @Celular, @TipoContrato, @FechaIngreso, @Observaciones, @ActualizadoPorId, GETDATE())";
            const string updateQuery = @"
                UPDATE Administrativo_FichaPersonal
                SET Area = @Area,
                    Cargo = @Cargo,
                    JefeInmediato = @JefeInmediato,
                    CorreoCorporativo = @CorreoCorporativo,
                    Telefono = @Telefono,
                    Celular = @Celular,
                    TipoContrato = @TipoContrato,
                    FechaIngreso = @FechaIngreso,
                    Observaciones = @Observaciones,
                    ActualizadoPorId = @ActualizadoPorId,
                    FechaActualizacion = GETDATE()
                WHERE UsuarioId = @UsuarioId";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    int existe;
                    using (SqlCommand cmd = new SqlCommand(checkQuery, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                        existe = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (SqlCommand cmd = new SqlCommand(existe > 0 ? updateQuery : insertQuery, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                        cmd.Parameters.AddWithValue("@Area", (object)area ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Cargo", (object)cargo ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@JefeInmediato", (object)jefeInmediato ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@CorreoCorporativo", (object)correoCorporativo ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Telefono", (object)telefono ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Celular", (object)celular ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@TipoContrato", (object)tipoContrato ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@FechaIngreso", (object)fechaIngreso ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Observaciones", (object)observaciones ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@ActualizadoPorId", actualizadoPorId);
                        cmd.ExecuteNonQuery();
                    }

                    RegistrarAuditoria(usuarioId, "CONFIG_FICHA_PERSONAL", "Se actualizó la ficha personal del colaborador.", actualizadoPorId, conn, trans);
                    trans.Commit();
                    return true;
                }
            }
        }

        public static DataTable ObtenerHistorialSalarial(int usuarioId)
        {
            const string query = @"
                SELECT
                    FechaVigencia,
                    SueldoAnterior,
                    NuevoSueldo,
                    Motivo
                FROM Administrativo_HistorialSalarial
                WHERE UsuarioId = @UsuarioId
                ORDER BY FechaVigencia DESC, IdHistorialSalarial DESC";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static bool RegistrarCambioSalarial(int usuarioId, decimal? sueldoAnterior, decimal? nuevoSueldo, string motivo, int registradoPorId)
        {
            if (sueldoAnterior == nuevoSueldo)
                return false;

            const string query = @"
                INSERT INTO Administrativo_HistorialSalarial
                (UsuarioId, FechaVigencia, SueldoAnterior, NuevoSueldo, Motivo, RegistradoPorId, FechaRegistro)
                VALUES
                (@UsuarioId, CAST(GETDATE() AS DATE), @SueldoAnterior, @NuevoSueldo, @Motivo, @RegistradoPorId, GETDATE())";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    using (SqlCommand cmd = new SqlCommand(query, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                        cmd.Parameters.AddWithValue("@SueldoAnterior", (object)sueldoAnterior ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@NuevoSueldo", (object)nuevoSueldo ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Motivo", (object)motivo ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@RegistradoPorId", registradoPorId);
                        cmd.ExecuteNonQuery();
                    }

                    string detalle = string.Format(
                        CultureInfo.InvariantCulture,
                        "Cambio salarial registrado. Anterior: {0}. Nuevo: {1}. Motivo: {2}",
                        sueldoAnterior.HasValue ? sueldoAnterior.Value.ToString("0.00", CultureInfo.InvariantCulture) : "sin valor",
                        nuevoSueldo.HasValue ? nuevoSueldo.Value.ToString("0.00", CultureInfo.InvariantCulture) : "sin valor",
                        string.IsNullOrWhiteSpace(motivo) ? "Actualización de ficha" : motivo);
                    RegistrarAuditoria(usuarioId, "HISTORIAL_SALARIAL", detalle, registradoPorId, conn, trans);
                    trans.Commit();
                    return true;
                }
            }
        }

        public static DataTable ObtenerVacacionesUsuario(int usuarioId)
        {
            string query = @"
                SELECT
                    IdVacacion,
                    Fecha,
                    " + ObtenerNombreDiaSql("Fecha") + @" AS NombreDia
                FROM Administrativo_Vacaciones
                WHERE UsuarioId = @UsuarioId
                ORDER BY Fecha";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static bool AgregarVacacionUsuario(int usuarioId, DateTime fecha, int registradoPorId)
        {
            const string query = @"
                IF NOT EXISTS (SELECT 1 FROM Administrativo_Vacaciones WHERE UsuarioId = @UsuarioId AND Fecha = @Fecha)
                BEGIN
                    INSERT INTO Administrativo_Vacaciones (UsuarioId, Fecha, RegistradoPorId, FechaRegistro)
                    VALUES (@UsuarioId, @Fecha, @RegistradoPorId, GETDATE())
                END";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    using (SqlCommand cmd = new SqlCommand(query, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                        cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
                        cmd.Parameters.AddWithValue("@RegistradoPorId", registradoPorId);
                        cmd.ExecuteNonQuery();
                    }

                    RegistrarAuditoria(usuarioId, "REGISTRO_VACACION", "Se programó vacaciones para " + fecha.ToString("yyyy-MM-dd") + ".", registradoPorId, conn, trans);
                    trans.Commit();
                    return true;
                }
            }
        }

        public static bool EliminarVacacionUsuario(int idVacacion, int registradoPorId)
        {
            const string queryGet = "SELECT UsuarioId, Fecha FROM Administrativo_Vacaciones WHERE IdVacacion = @IdVacacion";
            const string queryDelete = "DELETE FROM Administrativo_Vacaciones WHERE IdVacacion = @IdVacacion";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    int usuarioId = 0;
                    DateTime? fecha = null;

                    using (SqlCommand cmd = new SqlCommand(queryGet, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@IdVacacion", idVacacion);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                usuarioId = Convert.ToInt32(reader["UsuarioId"]);
                                fecha = Convert.ToDateTime(reader["Fecha"]);
                            }
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand(queryDelete, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@IdVacacion", idVacacion);
                        cmd.ExecuteNonQuery();
                    }

                    if (usuarioId > 0 && fecha.HasValue)
                        RegistrarAuditoria(usuarioId, "ELIMINAR_VACACION", "Se eliminó vacaciones del " + fecha.Value.ToString("yyyy-MM-dd") + ".", registradoPorId, conn, trans);

                    trans.Commit();
                    return true;
                }
            }
        }

        public static DataTable ObtenerVestimentaUsuario(int usuarioId)
        {
            const string query = @"
                SELECT
                    IdVestimenta,
                    FechaRegistro,
                    Observacion
                FROM Administrativo_Vestimenta
                WHERE UsuarioId = @UsuarioId
                ORDER BY FechaRegistro DESC, IdVestimenta DESC";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static bool AgregarVestimentaUsuario(int usuarioId, string observacion, int registradoPorId)
        {
            const string query = @"
                INSERT INTO Administrativo_Vestimenta (UsuarioId, FechaRegistro, Observacion, RegistradoPorId, FechaCreacion)
                VALUES (@UsuarioId, CAST(GETDATE() AS DATE), @Observacion, @RegistradoPorId, GETDATE())";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    using (SqlCommand cmd = new SqlCommand(query, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                        cmd.Parameters.AddWithValue("@Observacion", observacion);
                        cmd.Parameters.AddWithValue("@RegistradoPorId", registradoPorId);
                        cmd.ExecuteNonQuery();
                    }

                    RegistrarAuditoria(usuarioId, "REGISTRO_VESTIMENTA", "Se registró una observación de vestimenta.", registradoPorId, conn, trans);
                    trans.Commit();
                    return true;
                }
            }
        }

        public static bool EliminarVestimentaUsuario(int idVestimenta, int registradoPorId)
        {
            const string queryGet = "SELECT UsuarioId, FechaRegistro FROM Administrativo_Vestimenta WHERE IdVestimenta = @IdVestimenta";
            const string queryDelete = "DELETE FROM Administrativo_Vestimenta WHERE IdVestimenta = @IdVestimenta";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    int usuarioId = 0;
                    DateTime? fecha = null;

                    using (SqlCommand cmd = new SqlCommand(queryGet, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@IdVestimenta", idVestimenta);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                usuarioId = Convert.ToInt32(reader["UsuarioId"]);
                                fecha = Convert.ToDateTime(reader["FechaRegistro"]);
                            }
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand(queryDelete, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@IdVestimenta", idVestimenta);
                        cmd.ExecuteNonQuery();
                    }

                    if (usuarioId > 0 && fecha.HasValue)
                        RegistrarAuditoria(usuarioId, "ELIMINAR_VESTIMENTA", "Se eliminó una observación de vestimenta del " + fecha.Value.ToString("yyyy-MM-dd") + ".", registradoPorId, conn, trans);

                    trans.Commit();
                    return true;
                }
            }
        }

        public static DataTable ObtenerMultasUsuario(int usuarioId)
        {
            const string query = @"
                SELECT
                    IdMulta,
                    Fecha,
                    Valor,
                    Observacion
                FROM Administrativo_Multas
                WHERE UsuarioId = @UsuarioId
                ORDER BY Fecha DESC, IdMulta DESC";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static bool AgregarMultaUsuario(int usuarioId, DateTime fecha, decimal? valor, string observacion, int registradoPorId)
        {
            const string query = @"
                INSERT INTO Administrativo_Multas (UsuarioId, Fecha, Valor, Observacion, RegistradoPorId, FechaRegistro)
                VALUES (@UsuarioId, @Fecha, @Valor, @Observacion, @RegistradoPorId, GETDATE())";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    using (SqlCommand cmd = new SqlCommand(query, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                        cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
                        cmd.Parameters.AddWithValue("@Valor", (object)valor ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Observacion", (object)observacion ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@RegistradoPorId", registradoPorId);
                        cmd.ExecuteNonQuery();
                    }

                    string detalle = "Se registró una multa para " + fecha.ToString("yyyy-MM-dd") + ".";
                    if (valor.HasValue)
                        detalle += " Valor: " + valor.Value.ToString("0.00", CultureInfo.InvariantCulture) + ".";
                    RegistrarAuditoria(usuarioId, "REGISTRO_MULTA", detalle, registradoPorId, conn, trans);
                    trans.Commit();
                    return true;
                }
            }
        }

        public static bool EliminarMultaUsuario(int idMulta, int registradoPorId)
        {
            const string queryGet = "SELECT UsuarioId, Fecha FROM Administrativo_Multas WHERE IdMulta = @IdMulta";
            const string queryDelete = "DELETE FROM Administrativo_Multas WHERE IdMulta = @IdMulta";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    int usuarioId = 0;
                    DateTime? fecha = null;

                    using (SqlCommand cmd = new SqlCommand(queryGet, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@IdMulta", idMulta);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                usuarioId = Convert.ToInt32(reader["UsuarioId"]);
                                fecha = Convert.ToDateTime(reader["Fecha"]);
                            }
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand(queryDelete, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@IdMulta", idMulta);
                        cmd.ExecuteNonQuery();
                    }

                    if (usuarioId > 0 && fecha.HasValue)
                        RegistrarAuditoria(usuarioId, "ELIMINAR_MULTA", "Se eliminó una multa del " + fecha.Value.ToString("yyyy-MM-dd") + ".", registradoPorId, conn, trans);

                    trans.Commit();
                    return true;
                }
            }
        }

        public static DataTable ObtenerIndicadoresAdministrativosMes(int anio, int mes)
        {
            const string query = @"
                SELECT
                    (SELECT COUNT(1) FROM Usuario WHERE usu_estado = 'A' OR usu_estado IS NULL) AS TotalPersonal,
                    (SELECT COUNT(1) FROM Asistencia_Novedades WHERE Estado = 'PENDIENTE') AS SolicitudesPendientes,
                    (SELECT COUNT(1) FROM Administrativo_Vacaciones WHERE YEAR(Fecha) = @Anio AND MONTH(Fecha) = @Mes) AS VacacionesMes,
                    (SELECT COUNT(1) FROM Administrativo_Vestimenta WHERE YEAR(FechaRegistro) = @Anio AND MONTH(FechaRegistro) = @Mes) AS VestimentaMes,
                    (SELECT COUNT(1) FROM Administrativo_Multas WHERE YEAR(Fecha) = @Anio AND MONTH(Fecha) = @Mes) AS MultasMes,
                    ISNULL((SELECT SUM(Valor) FROM Administrativo_Multas WHERE YEAR(Fecha) = @Anio AND MONTH(Fecha) = @Mes), 0) AS ValorMultasMes,
                    (SELECT COUNT(DISTINCT UsuarioId) FROM Asistencia_Horarios) AS PersonalConHorario,
                    (SELECT COUNT(1) FROM Asistencia_Marcaciones WHERE YEAR(Fecha) = @Anio AND MONTH(Fecha) = @Mes) AS MarcacionesMes";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@Anio", anio);
                cmd.Parameters.AddWithValue("@Mes", mes);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static DataTable ObtenerTopMultasMes(int anio, int mes)
        {
            string query = @"
                SELECT TOP 10
                    " + ObtenerNombreUsuarioSql("U") + @" AS NombreUsuario,
                    COUNT(1) AS TotalMultas,
                    ISNULL(SUM(M.Valor), 0) AS ValorAcumulado
                FROM Administrativo_Multas M
                INNER JOIN Usuario U ON U.usu_secuencial = M.UsuarioId
                WHERE YEAR(M.Fecha) = @Anio AND MONTH(M.Fecha) = @Mes
                GROUP BY " + ObtenerNombreUsuarioSql("U") + @"
                ORDER BY COUNT(1) DESC, ISNULL(SUM(M.Valor), 0) DESC";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@Anio", anio);
                cmd.Parameters.AddWithValue("@Mes", mes);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static DataTable ObtenerTopVestimentaMes(int anio, int mes)
        {
            string query = @"
                SELECT TOP 10
                    " + ObtenerNombreUsuarioSql("U") + @" AS NombreUsuario,
                    COUNT(1) AS Observaciones,
                    MAX(V.FechaRegistro) AS UltimaFecha
                FROM Administrativo_Vestimenta V
                INNER JOIN Usuario U ON U.usu_secuencial = V.UsuarioId
                WHERE YEAR(V.FechaRegistro) = @Anio AND MONTH(V.FechaRegistro) = @Mes
                GROUP BY " + ObtenerNombreUsuarioSql("U") + @"
                ORDER BY COUNT(1) DESC, MAX(V.FechaRegistro) DESC";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@Anio", anio);
                cmd.Parameters.AddWithValue("@Mes", mes);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static DataTable ObtenerVacacionesMes(int anio, int mes)
        {
            string query = @"
                SELECT
                    V.IdVacacion,
                    V.Fecha,
                    " + ObtenerNombreUsuarioSql("U") + @" AS NombreUsuario
                FROM Administrativo_Vacaciones V
                INNER JOIN Usuario U ON U.usu_secuencial = V.UsuarioId
                WHERE YEAR(V.Fecha) = @Anio AND MONTH(V.Fecha) = @Mes
                ORDER BY V.Fecha, NombreUsuario";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@Anio", anio);
                cmd.Parameters.AddWithValue("@Mes", mes);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }
    }
}
