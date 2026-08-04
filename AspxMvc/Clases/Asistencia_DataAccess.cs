using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace AspxMvc.Clases
{
    public class Asistencia_DataAccess
    {
        private static string GetConnectionString()
        {
            // Busca la cadena de conexión en el Web.config por defecto
            string connName = "TFacturacionConnectionString1";
            if (ConfigurationManager.ConnectionStrings[connName] != null)
            {
                return ConfigurationManager.ConnectionStrings[connName].ConnectionString;
            }
            // Fallback en caso de que utilicen DefaultConnection
            if (ConfigurationManager.ConnectionStrings["DefaultConnection"] != null)
            {
                return ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString;
            }
            throw new Exception("No se encontró la cadena de conexión 'ConexionDB' o 'DefaultConnection' en el Web.config.");
        }

        public static TimeZoneInfo ObtenerZonaHorariaEcuador()
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
            }
            catch
            {
                try
                {
                    return TimeZoneInfo.FindSystemTimeZoneById("America/Guayaquil");
                }
                catch
                {
                    return TimeZoneInfo.Local;
                }
            }
        }

        public static DateTime ObtenerAhoraEcuador()
        {
            return TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ObtenerZonaHorariaEcuador());
        }

        public static DateTime ObtenerHoyEcuador()
        {
            return ObtenerAhoraEcuador().Date;
        }

        private static int ObtenerDiaSemana(DateTime fecha)
        {
            switch (fecha.DayOfWeek)
            {
                case DayOfWeek.Monday: return 1;
                case DayOfWeek.Tuesday: return 2;
                case DayOfWeek.Wednesday: return 3;
                case DayOfWeek.Thursday: return 4;
                case DayOfWeek.Friday: return 5;
                case DayOfWeek.Saturday: return 6;
                default: return 7;
            }
        }

        private static bool EsFinDeSemana(DateTime fecha)
        {
            return fecha.DayOfWeek == DayOfWeek.Saturday || fecha.DayOfWeek == DayOfWeek.Sunday;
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

        private static bool FechaFinSemanaPermitida(DateTime fecha, SqlConnection conn, SqlTransaction trans)
        {
            const string query = "SELECT COUNT(1) FROM Asistencia_FechasFinSemanaPermitidas WHERE Fecha = @Fecha";
            using (SqlCommand cmd = new SqlCommand(query, conn, trans))
            {
                cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private static bool FechaEntradaTempranaPermitida(int usuarioId, DateTime fecha, SqlConnection conn, SqlTransaction trans)
        {
            const string query = "SELECT COUNT(1) FROM Asistencia_FechasEntradaTemprana WHERE UsuarioId = @UsuarioId AND Fecha = @Fecha";
            using (SqlCommand cmd = new SqlCommand(query, conn, trans))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private class HorarioDia
        {
            public TimeSpan? HoraEntrada { get; set; }
            public TimeSpan? HoraSalidaAlmuerzo { get; set; }
            public TimeSpan? HoraEntradaAlmuerzo { get; set; }
            public TimeSpan? HoraSalida { get; set; }
        }

        public class RecordatorioTimbradoInfo
        {
            public string Tipo { get; set; }
            public string Etiqueta { get; set; }
            public string HoraProgramada { get; set; }
            public string InicioVentana { get; set; }
            public string FinVentana { get; set; }
            public bool Completado { get; set; }
            public bool Habilitado { get; set; }
        }

        public class AgendaTimbradoDiaInfo
        {
            public string Fecha { get; set; }
            public string HoraActual { get; set; }
            public string TipoHorario { get; set; }
            public bool EsDiaLaborable { get; set; }
            public bool TieneHorario { get; set; }
            public List<RecordatorioTimbradoInfo> Recordatorios { get; set; }
        }

        private static HorarioDia ObtenerHorarioProgramadoDia(int usuarioId, int diaSemana, SqlConnection conn, SqlTransaction trans)
        {
            const string query = "SELECT TOP 1 HoraEntrada, HoraSalidaAlmuerzo, HoraEntradaAlmuerzo, HoraSalida FROM Asistencia_Horarios WHERE UsuarioId = @UsuarioId AND DiaSemana = @DiaSemana";
            using (SqlCommand cmd = new SqlCommand(query, conn, trans))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                cmd.Parameters.AddWithValue("@DiaSemana", diaSemana);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new HorarioDia
                        {
                            HoraEntrada = reader["HoraEntrada"] != DBNull.Value ? (TimeSpan?)reader["HoraEntrada"] : null,
                            HoraSalidaAlmuerzo = reader["HoraSalidaAlmuerzo"] != DBNull.Value ? (TimeSpan?)reader["HoraSalidaAlmuerzo"] : null,
                            HoraEntradaAlmuerzo = reader["HoraEntradaAlmuerzo"] != DBNull.Value ? (TimeSpan?)reader["HoraEntradaAlmuerzo"] : null,
                            HoraSalida = reader["HoraSalida"] != DBNull.Value ? (TimeSpan?)reader["HoraSalida"] : null
                        };
                    }
                }
            }
            return null;
        }

        private static string ObtenerTipoHorarioUsuario(int usuarioId, SqlConnection conn, SqlTransaction trans)
        {
            const string query = "SELECT TOP 1 TipoHorario FROM Asistencia_ConfiguracionUsuario WHERE UsuarioId = @UsuarioId";
            using (SqlCommand cmd = new SqlCommand(query, conn, trans))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                object valor = cmd.ExecuteScalar();
                if (valor == null || valor == DBNull.Value)
                    return "REGULAR";

                return Convert.ToString(valor);
            }
        }

        private static bool FechaHorarioEspecialLaborable(int usuarioId, DateTime fecha, SqlConnection conn, SqlTransaction trans)
        {
            const string query = "SELECT COUNT(1) FROM Asistencia_HorarioEspecialCalendario WHERE UsuarioId = @UsuarioId AND Fecha = @Fecha";
            using (SqlCommand cmd = new SqlCommand(query, conn, trans))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
                return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
            }
        }

        private static bool EsDiaLaborableUsuario(int usuarioId, DateTime fecha, SqlConnection conn, SqlTransaction trans, out string tipoHorario)
        {
            tipoHorario = ObtenerTipoHorarioUsuario(usuarioId, conn, trans);
            if (string.Equals(tipoHorario, "ESPECIAL", StringComparison.OrdinalIgnoreCase))
                return FechaHorarioEspecialLaborable(usuarioId, fecha, conn, trans);

            return !EsFinDeSemana(fecha) || FechaFinSemanaPermitida(fecha, conn, trans);
        }

        private static Dictionary<string, object> ObtenerMarcacionesDia(int usuarioId, DateTime fechaActual, SqlConnection conn, SqlTransaction trans)
        {
            var marcacion = new Dictionary<string, object>();
            const string query = @"
                SELECT HoraEntrada, HoraEntradaReal, HoraSalidaAlmuerzo, HoraEntradaAlmuerzo, HoraSalida, EsFinSemanaAutorizado
                FROM Asistencia_Marcaciones
                WHERE UsuarioId = @UsuarioId AND Fecha = @Fecha";

            using (SqlCommand cmd = new SqlCommand(query, conn, trans))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                cmd.Parameters.AddWithValue("@Fecha", fechaActual.Date);
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        marcacion["entrada"] = reader["HoraEntrada"] != DBNull.Value ? ((DateTime)reader["HoraEntrada"]).ToString("HH:mm") : null;
                        marcacion["entradaReal"] = reader["HoraEntradaReal"] != DBNull.Value ? ((DateTime)reader["HoraEntradaReal"]).ToString("HH:mm") : null;
                        marcacion["salidaAlmuerzo"] = reader["HoraSalidaAlmuerzo"] != DBNull.Value ? ((DateTime)reader["HoraSalidaAlmuerzo"]).ToString("HH:mm") : null;
                        marcacion["entradaAlmuerzo"] = reader["HoraEntradaAlmuerzo"] != DBNull.Value ? ((DateTime)reader["HoraEntradaAlmuerzo"]).ToString("HH:mm") : null;
                        marcacion["salida"] = reader["HoraSalida"] != DBNull.Value ? ((DateTime)reader["HoraSalida"]).ToString("HH:mm") : null;
                        marcacion["esFinSemanaAutorizado"] = reader["EsFinSemanaAutorizado"] != DBNull.Value && (bool)reader["EsFinSemanaAutorizado"];
                    }
                }
            }

            return marcacion;
        }

        private static RecordatorioTimbradoInfo CrearRecordatorio(string tipo, string etiqueta, DateTime fecha, TimeSpan horaProgramada, bool completado)
        {
            DateTime inicioVentana = fecha.Add(horaProgramada).AddMinutes(-5);
            DateTime finVentana = fecha.Add(horaProgramada);

            return new RecordatorioTimbradoInfo
            {
                Tipo = tipo,
                Etiqueta = etiqueta,
                HoraProgramada = fecha.Add(horaProgramada).ToString("HH:mm"),
                InicioVentana = inicioVentana.ToString("HH:mm"),
                FinVentana = finVentana.ToString("HH:mm"),
                Completado = completado,
                Habilitado = false
            };
        }
        #region CONTROL DE JORNADA (MARCACIONES)
        public static Dictionary<string, object> ObtenerMarcacionesHoy(int usuarioId)
        {
            DateTime fechaActual = ObtenerHoyEcuador();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                return ObtenerMarcacionesDia(usuarioId, fechaActual, conn, null);
            }
        }

        public static AgendaTimbradoDiaInfo ObtenerAgendaTimbradoHoy(int usuarioId)
        {
            DateTime ahora = ObtenerAhoraEcuador();
            DateTime fecha = ahora.Date;
            var agenda = new AgendaTimbradoDiaInfo
            {
                Fecha = fecha.ToString("yyyy-MM-dd"),
                HoraActual = ahora.ToString("HH:mm:ss"),
                TipoHorario = "REGULAR",
                EsDiaLaborable = false,
                TieneHorario = false,
                Recordatorios = new List<RecordatorioTimbradoInfo>()
            };

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();

                string tipoHorario;
                agenda.EsDiaLaborable = EsDiaLaborableUsuario(usuarioId, fecha, conn, null, out tipoHorario);
                agenda.TipoHorario = tipoHorario ?? "REGULAR";

                HorarioDia horario = ObtenerHorarioProgramadoDia(usuarioId, ObtenerDiaSemana(fecha), conn, null);
                if (horario == null)
                    return agenda;

                agenda.TieneHorario = horario.HoraEntrada.HasValue || horario.HoraSalidaAlmuerzo.HasValue || horario.HoraEntradaAlmuerzo.HasValue || horario.HoraSalida.HasValue;
                if (!agenda.TieneHorario || !agenda.EsDiaLaborable)
                    return agenda;

                Dictionary<string, object> marcaciones = ObtenerMarcacionesDia(usuarioId, fecha, conn, null);

                if (horario.HoraEntrada.HasValue)
                {
                    agenda.Recordatorios.Add(CrearRecordatorio(
                        "Entrada",
                        "tu entrada",
                        fecha,
                        horario.HoraEntrada.Value,
                        marcaciones.ContainsKey("entrada") && marcaciones["entrada"] != null));
                }

                if (horario.HoraSalidaAlmuerzo.HasValue)
                {
                    agenda.Recordatorios.Add(CrearRecordatorio(
                        "SalidaAlmuerzo",
                        "tu salida a almuerzo",
                        fecha,
                        horario.HoraSalidaAlmuerzo.Value,
                        marcaciones.ContainsKey("salidaAlmuerzo") && marcaciones["salidaAlmuerzo"] != null));
                }

                if (horario.HoraEntradaAlmuerzo.HasValue)
                {
                    agenda.Recordatorios.Add(CrearRecordatorio(
                        "EntradaAlmuerzo",
                        "tu regreso de almuerzo",
                        fecha,
                        horario.HoraEntradaAlmuerzo.Value,
                        marcaciones.ContainsKey("entradaAlmuerzo") && marcaciones["entradaAlmuerzo"] != null));
                }

                if (horario.HoraSalida.HasValue)
                {
                    agenda.Recordatorios.Add(CrearRecordatorio(
                        "Salida",
                        "tu salida",
                        fecha,
                        horario.HoraSalida.Value,
                        marcaciones.ContainsKey("salida") && marcaciones["salida"] != null));
                }

                foreach (RecordatorioTimbradoInfo recordatorio in agenda.Recordatorios)
                {
                    recordatorio.Habilitado = !recordatorio.Completado;
                }
            }

            return agenda;
        }
        public static bool RegistrarMarcacion(int usuarioId, string tipoMarcacion, string observacion = null)
        {
            string colName = "";
            switch (tipoMarcacion)
            {
                case "Entrada": colName = "HoraEntrada"; break;
                case "SalidaAlmuerzo": colName = "HoraSalidaAlmuerzo"; break;
                case "EntradaAlmuerzo": colName = "HoraEntradaAlmuerzo"; break;
                case "Salida": colName = "HoraSalida"; break;
                default: throw new ArgumentException("Tipo de marcación inválido");
            }
            DateTime ahora = ObtenerAhoraEcuador();
            DateTime fecha = ahora.Date;
            bool esFinSemanaAutorizado = false;
            string checkQuery = "SELECT HoraSalidaAlmuerzo FROM Asistencia_Marcaciones WHERE UsuarioId = @UsuarioId AND Fecha = @Fecha";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    try
                    {
                        if (EsFinDeSemana(ahora))
                        {
                            esFinSemanaAutorizado = FechaFinSemanaPermitida(fecha, conn, trans);
                            if (!esFinSemanaAutorizado)
                                throw new Exception("Hoy no está habilitado para timbrar en fin de semana.");
                        }

                        DateTime valorMarcacion = ahora;
                        HorarioDia horario = ObtenerHorarioProgramadoDia(usuarioId, ObtenerDiaSemana(ahora), conn, trans);
                        // bool requiereJustificacion = false;
                        int minutosJustificacion = 0;

                        if (tipoMarcacion == "Entrada")
                        {
                            bool permiteTemprano = FechaEntradaTempranaPermitida(usuarioId, fecha, conn, trans);
                            if (horario != null && horario.HoraEntrada.HasValue)
                            {
                                DateTime horaProgramada = fecha.Add(horario.HoraEntrada.Value);
                                if (!permiteTemprano && valorMarcacion < horaProgramada)
                                    valorMarcacion = horaProgramada;
                                else if (valorMarcacion > horaProgramada)
                                {
                                    // requiereJustificacion = true;
                                    minutosJustificacion = Math.Max(1, Convert.ToInt32(Math.Ceiling((valorMarcacion - horaProgramada).TotalMinutes)));
                                }
                            }
                        }

                        int count = 0;
                        DateTime? salidaAlmuerzoReal = null;
                        using (SqlCommand cmd = new SqlCommand(checkQuery, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                            cmd.Parameters.AddWithValue("@Fecha", fecha);
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    count = 1;
                                    if (reader["HoraSalidaAlmuerzo"] != DBNull.Value)
                                        salidaAlmuerzoReal = (DateTime)reader["HoraSalidaAlmuerzo"];
                                }
                            }
                        }

                        if (tipoMarcacion == "SalidaAlmuerzo")
                        {
                            if (horario != null && horario.HoraSalidaAlmuerzo.HasValue)
                            {
                                DateTime horaProgramada = fecha.Add(horario.HoraSalidaAlmuerzo.Value);
                                if (ahora > horaProgramada.AddSeconds(59))
                                {
                                    // requiereJustificacion = true;
                                    minutosJustificacion = Math.Max(1, Convert.ToInt32(Math.Ceiling((ahora - horaProgramada).TotalMinutes)));
                                }
                            }
                        }
                        else if (tipoMarcacion == "EntradaAlmuerzo")
                        {
                            if (horario != null && horario.HoraSalidaAlmuerzo.HasValue && horario.HoraEntradaAlmuerzo.HasValue && salidaAlmuerzoReal.HasValue)
                            {
                                TimeSpan duracionAlmuerzoProgramada = horario.HoraEntradaAlmuerzo.Value - horario.HoraSalidaAlmuerzo.Value;
                                DateTime horaMinimaRegreso = salidaAlmuerzoReal.Value.Add(duracionAlmuerzoProgramada);
                                
                                if (ahora < horaMinimaRegreso)
                                    throw new Exception($"No puedes timbrar tu regreso de almuerzo antes de cumplir tu hora asignada (hora mínima de regreso: {horaMinimaRegreso:HH:mm}).");

                                DateTime horaProgramadaRegreso = fecha.Add(horario.HoraEntradaAlmuerzo.Value);
                                if (ahora > horaProgramadaRegreso)
                                {
                                    // requiereJustificacion = true;
                                    minutosJustificacion = Math.Max(1, Convert.ToInt32(Math.Ceiling((ahora - horaProgramadaRegreso).TotalMinutes)));
                                }
                            }
                        }

                        string execQuery;
                        if (tipoMarcacion == "Entrada")
                        {
                            execQuery = count > 0
                                ? "UPDATE Asistencia_Marcaciones SET HoraEntrada = @Valor, HoraEntradaReal = @HoraReal, EsFinSemanaAutorizado = @EsFinSemanaAutorizado WHERE UsuarioId = @UsuarioId AND Fecha = @Fecha"
                                : "INSERT INTO Asistencia_Marcaciones (UsuarioId, Fecha, HoraEntrada, HoraEntradaReal, EsFinSemanaAutorizado) VALUES (@UsuarioId, @Fecha, @Valor, @HoraReal, @EsFinSemanaAutorizado)";
                        }
                        else
                        {
                            execQuery = count > 0
                                ? $"UPDATE Asistencia_Marcaciones SET {colName} = @Valor, EsFinSemanaAutorizado = @EsFinSemanaAutorizado WHERE UsuarioId = @UsuarioId AND Fecha = @Fecha"
                                : $"INSERT INTO Asistencia_Marcaciones (UsuarioId, Fecha, {colName}, EsFinSemanaAutorizado) VALUES (@UsuarioId, @Fecha, @Valor, @EsFinSemanaAutorizado)";
                        }

                        using (SqlCommand cmd = new SqlCommand(execQuery, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                            cmd.Parameters.AddWithValue("@Fecha", fecha);
                            cmd.Parameters.AddWithValue("@Valor", valorMarcacion);
                            cmd.Parameters.AddWithValue("@EsFinSemanaAutorizado", esFinSemanaAutorizado);
                            if (tipoMarcacion == "Entrada")
                                cmd.Parameters.AddWithValue("@HoraReal", ahora);
                            cmd.ExecuteNonQuery();
                        }

                        if (!string.IsNullOrWhiteSpace(observacion))
                        {
                            string justificacionQuery = @"
                                INSERT INTO Asistencia_Novedades 
                                (UsuarioId, TipoNovedad, SubTipo, FechaInicio, FechaFin, Observacion, Estado, MinutosSolicitados, FechaRegistro) 
                                VALUES 
                                (@UsuarioId, 'JUSTIFICACION_ATRASO', @SubTipo, @FechaInicio, @FechaFin, @Observacion, 'PENDIENTE', @MinutosSolicitados, GETDATE())";
                            using (SqlCommand cmd = new SqlCommand(justificacionQuery, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                                cmd.Parameters.AddWithValue("@SubTipo", "ATRASO_" + tipoMarcacion.ToUpper());
                                cmd.Parameters.AddWithValue("@FechaInicio", ahora);
                                cmd.Parameters.AddWithValue("@FechaFin", ahora);
                                cmd.Parameters.AddWithValue("@Observacion", observacion.Trim());
                                cmd.Parameters.AddWithValue("@MinutosSolicitados", minutosJustificacion);
                                cmd.ExecuteNonQuery();
                            }
                        }

                        string detalleAuditoria = $"Marcación de {tipoMarcacion} registrada con éxito.";
                        if (!string.IsNullOrWhiteSpace(observacion))
                            detalleAuditoria += " Observación: " + observacion.Trim();

                        RegistrarAuditoria(usuarioId, $"MARCACION_{tipoMarcacion.ToUpper()}", detalleAuditoria, null, conn, trans);
                        trans.Commit();
                        return true;
                    }
                    catch (Exception)
                    {
                        trans.Rollback();
                        throw;
                    }
                }
            }
        }
        #endregion
        #region PERMISOS, AUSENCIAS E INACTIVIDADES
        public static bool SolicitarPermiso(int usuarioId, string tipoNovedad, string subTipo, DateTime fechaInicio, DateTime fechaFin, string observacion, int minutosSolicitados)
        {
            string query = @"
                INSERT INTO Asistencia_Novedades 
                (UsuarioId, TipoNovedad, SubTipo, FechaInicio, FechaFin, Observacion, Estado, MinutosSolicitados, FechaRegistro) 
                VALUES 
                (@UsuarioId, @TipoNovedad, @SubTipo, @FechaInicio, @FechaFin, @Observacion, 'PENDIENTE', @MinutosSolicitados, GETDATE())";
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                    cmd.Parameters.AddWithValue("@TipoNovedad", tipoNovedad);
                    cmd.Parameters.AddWithValue("@SubTipo", subTipo);
                    cmd.Parameters.AddWithValue("@FechaInicio", fechaInicio);
                    cmd.Parameters.AddWithValue("@FechaFin", fechaFin);
                    cmd.Parameters.AddWithValue("@Observacion", (object)observacion ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@MinutosSolicitados", minutosSolicitados);
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                    if (rows > 0)
                    {
                        RegistrarAuditoria(usuarioId, "SOLICITAR_PERMISO", $"Solicitud de {subTipo} por {minutosSolicitados} minutos.", null);
                        return true;
                    }
                }
            }
            return false;
        }
        public static bool ReportarAusencia(int usuarioId, string subTipo, DateTime fechaInicio, DateTime fechaFin, string motivo, string clienteInstitucion, string evidenciaUrl)
        {
            // Las ausencias laborales no requieren aprobación (Estado = 'REPORTE')
            string query = @"
                INSERT INTO Asistencia_Novedades 
                (UsuarioId, TipoNovedad, SubTipo, FechaInicio, FechaFin, Observacion, Estado, ClienteInstitucion, EvidenciaUrl, FechaRegistro) 
                VALUES 
                (@UsuarioId, 'AUSENCIA_LABORAL', @SubTipo, @FechaInicio, @FechaFin, @Observacion, 'REPORTE', @ClienteInstitucion, @EvidenciaUrl, GETDATE())";
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                    cmd.Parameters.AddWithValue("@SubTipo", subTipo);
                    cmd.Parameters.AddWithValue("@FechaInicio", fechaInicio);
                    cmd.Parameters.AddWithValue("@FechaFin", fechaFin);
                    cmd.Parameters.AddWithValue("@Observacion", (object)motivo ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ClienteInstitucion", (object)clienteInstitucion ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@EvidenciaUrl", (object)evidenciaUrl ?? DBNull.Value);
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                    if (rows > 0)
                    {
                        RegistrarAuditoria(usuarioId, "REPORTAR_AUSENCIA", $"Ausencia reportada: {subTipo} en {clienteInstitucion}.", null);
                        return true;
                    }
                }
            }
            return false;
        }
        public static bool RegistrarInactividad(int usuarioId, DateTime fechaInicio, DateTime fechaFin, int minutosTotal, string opcionSeleccionada)
        {
            // Las inactividades automáticas o pausas personales se guardan con Estado = 'REPORTE' o 'PENDIENTE'
            // Si es "INACTIVIDAD_AUTO" (no contestó), se guarda para revisión (Estado = 'PENDIENTE')
            // Si contestó "Estoy en reunión" o similar, es justificado (Estado = 'REPORTE')
            string estado = (opcionSeleccionada == "INACTIVIDAD_AUTO") ? "PENDIENTE" : "REPORTE";
            string query = @"
                INSERT INTO Asistencia_Novedades 
                (UsuarioId, TipoNovedad, SubTipo, FechaInicio, FechaFin, Observacion, Estado, MinutosSolicitados, MinutosUtilizados, DiferenciaMinutos, FechaRegistro) 
                VALUES 
                (@UsuarioId, 'INACTIVIDAD', @SubTipo, @FechaInicio, @FechaFin, @Observacion, @Estado, 0, @MinutosUtilizados, @MinutosUtilizados, GETDATE())";
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                    cmd.Parameters.AddWithValue("@SubTipo", opcionSeleccionada);
                    cmd.Parameters.AddWithValue("@FechaInicio", fechaInicio);
                    cmd.Parameters.AddWithValue("@FechaFin", fechaFin);
                    cmd.Parameters.AddWithValue("@Observacion", opcionSeleccionada == "INACTIVIDAD_AUTO" ? "Ausencia detectada automáticamente (inactividad > 15min)" : "Inactividad justificada por el usuario");
                    cmd.Parameters.AddWithValue("@Estado", estado);
                    cmd.Parameters.AddWithValue("@MinutosUtilizados", minutosTotal);
                    conn.Open();
                    int rows = cmd.ExecuteNonQuery();
                    if (rows > 0)
                    {
                        RegistrarAuditoria(usuarioId, "REGISTRO_INACTIVIDAD", $"Inactividad de {minutosTotal} min: {opcionSeleccionada}.", null);
                        return true;
                    }
                }
            }
            return false;
        }
        #endregion
        #region PANEL DE ADMINISTRACIÓN (MÉTODOS WEBFORMS)
        public static DataTable ObtenerSolicitudesPendientes()
        {
            string query = @"
                SELECT N.IdNovedad, N.UsuarioId, N.TipoNovedad, N.SubTipo, N.FechaInicio, N.FechaFin, N.Observacion, N.MinutosSolicitados, N.FechaRegistro,
                       " + ObtenerNombreUsuarioSql("U") + @" AS NombreUsuario
                FROM Asistencia_Novedades N
                LEFT JOIN Usuario U ON U.usu_secuencial = N.UsuarioId
                WHERE N.Estado IN ('PENDIENTE', 'REPORTE')
                ORDER BY N.FechaRegistro DESC";
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                using (SqlDataAdapter da = new SqlDataAdapter(query, conn))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }
        public static bool ProcesarSolicitud(int novedadId, string nuevoEstado, int aprobadorId, int minutosAprobados, string comentario)
        {
            string querySelect = "SELECT UsuarioId, TipoNovedad, SubTipo, MinutosSolicitados FROM Asistencia_Novedades WHERE IdNovedad = @IdNovedad";
            string queryUpdate = @"
                UPDATE Asistencia_Novedades 
                SET Estado = @Estado, AprobadoPor = @AprobadorId, MinutosAprobados = @MinutosAprobados, 
                    DiferenciaMinutos = ABS(MinutosSolicitados - @MinutosAprobados), Observacion = @Observacion
                WHERE IdNovedad = @IdNovedad";
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    try
                    {
                        int usuarioId = 0;
                        string tipo = "", subTipo = "";
                        int minSolicitados = 0;
                        using (SqlCommand cmd = new SqlCommand(querySelect, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@IdNovedad", novedadId);
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    usuarioId = (int)reader["UsuarioId"];
                                    tipo = reader["TipoNovedad"].ToString();
                                    subTipo = reader["SubTipo"].ToString();
                                    minSolicitados = reader["MinutosSolicitados"] != DBNull.Value ? (int)reader["MinutosSolicitados"] : 0;
                                }
                            }
                        }
                        using (SqlCommand cmd = new SqlCommand(queryUpdate, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@IdNovedad", novedadId);
                            cmd.Parameters.AddWithValue("@Estado", nuevoEstado);
                            cmd.Parameters.AddWithValue("@AprobadorId", aprobadorId);
                            cmd.Parameters.AddWithValue("@MinutosAprobados", minutosAprobados);
                            cmd.Parameters.AddWithValue("@Observacion", (object)comentario ?? DBNull.Value);
                            cmd.ExecuteNonQuery();
                        }
                        // Registrar auditoría
                        string accion = nuevoEstado == "APROBADO" ? "APROBAR_NOVEDAD" : "RECHAZAR_NOVEDAD";
                        string detalleAuditoria = $"{accion} - Novedad ID: {novedadId} ({tipo}/{subTipo}). Solicitado: {minSolicitados} min. Aprobado: {minutosAprobados} min. Comentarios: {comentario}";
                        RegistrarAuditoria(usuarioId, accion, detalleAuditoria, aprobadorId, conn, trans);
                        trans.Commit();
                        return true;
                    }
                    catch (Exception)
                    {
                        trans.Rollback();
                        throw;
                    }
                }
            }
        }
        public static DataTable ObtenerReporteDiario(DateTime fecha)
        {
            string query = @"
                SELECT M.UsuarioId, " + ObtenerNombreUsuarioSql("U") + @" AS NombreUsuario,
                       M.Fecha, M.HoraEntrada, M.HoraSalidaAlmuerzo, M.HoraEntradaAlmuerzo, M.HoraSalida,
                       -- Calcular minutos trabajados (excluyendo almuerzo si aplica)
                       DATEDIFF(MINUTE, M.HoraEntrada, M.HoraSalida) - ISNULL(DATEDIFF(MINUTE, M.HoraSalidaAlmuerzo, M.HoraEntradaAlmuerzo), 0) AS MinutosTrabajados,
                       DATEDIFF(MINUTE, M.HoraSalidaAlmuerzo, M.HoraEntradaAlmuerzo) AS MinutosAlmuerzo,
                       -- Horas concedidas y utilizadas de permisos
                       ISNULL((SELECT SUM(MinutosSolicitados) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND CAST(FechaInicio AS DATE) = M.Fecha AND Estado = 'APROBADO'), 0) AS MinutosConcedidos,
                       ISNULL((SELECT SUM(MinutosUtilizados) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND CAST(FechaInicio AS DATE) = M.Fecha AND Estado = 'APROBADO'), 0) AS MinutosUtilizados,
                       ISNULL((SELECT SUM(DiferenciaMinutos) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND CAST(FechaInicio AS DATE) = M.Fecha AND Estado = 'APROBADO'), 0) AS MinutosDiferencia,
                       -- Ausencias reportadas
                       ISNULL((SELECT COUNT(1) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND CAST(FechaInicio AS DATE) = M.Fecha AND Estado = 'REPORTE' AND TipoNovedad = 'AUSENCIA_LABORAL'), 0) AS AusenciasLaborales,
                       -- Ausencias automáticas detectadas
                       ISNULL((SELECT COUNT(1) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND CAST(FechaInicio AS DATE) = M.Fecha AND Estado = 'PENDIENTE' AND SubTipo = 'INACTIVIDAD_AUTO'), 0) AS AusenciasAutomaticas,
                       -- Justificaciones
                       ISNULL((SELECT COUNT(1) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND CAST(FechaInicio AS DATE) = M.Fecha AND Estado = 'PENDIENTE' AND TipoNovedad = 'JUSTIFICACION_ATRASO'), 0) AS JustificacionesPendientes,
                       ISNULL((SELECT COUNT(1) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND CAST(FechaInicio AS DATE) = M.Fecha AND Estado = 'APROBADO' AND TipoNovedad = 'JUSTIFICACION_ATRASO'), 0) AS JustificacionesAprobadas
                FROM Asistencia_Marcaciones M
                LEFT JOIN Usuario U ON U.usu_secuencial = M.UsuarioId
                WHERE M.Fecha = CAST(@Fecha AS DATE)";
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.CommandTimeout = 120;
                    cmd.Parameters.AddWithValue("@Fecha", fecha);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            return dt;
        }
        public static DataTable ObtenerJustificacionesAtrasoAprobadas(DateTime fechaInicio, DateTime fechaFin)
        {
            const string query = @"
                SELECT UsuarioId, CAST(FechaInicio AS DATE) AS Fecha, SubTipo,
                       ISNULL(MinutosAprobados, ISNULL(MinutosSolicitados, 0)) AS MinutosAprobados
                FROM Asistencia_Novedades
                WHERE TipoNovedad = 'JUSTIFICACION_ATRASO' AND Estado = 'APROBADO'
                  AND CAST(FechaInicio AS DATE) >= @Inicio AND CAST(FechaInicio AS DATE) <= @Fin";
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Inicio", fechaInicio.Date);
                cmd.Parameters.AddWithValue("@Fin", fechaFin.Date);
                conn.Open();
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }
        public static DataTable ObtenerReporteMensual(int anio, int mes)
        {
            string query = @"
                SELECT M.UsuarioId, " + ObtenerNombreUsuarioSql("U") + @" AS NombreUsuario,
                       COUNT(DISTINCT M.Fecha) AS DiasLaborados,
                       SUM(DATEDIFF(MINUTE, M.HoraEntrada, M.HoraSalida) - ISNULL(DATEDIFF(MINUTE, M.HoraSalidaAlmuerzo, M.HoraEntradaAlmuerzo), 0)) / 60.0 AS HorasTrabajadas,
                       ISNULL((SELECT COUNT(1) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND MONTH(FechaInicio) = @Mes AND YEAR(FechaInicio) = @Anio AND Estado = 'APROBADO'), 0) AS NumeroPermisos,
                       ISNULL((SELECT SUM(ISNULL(MinutosAprobados, MinutosSolicitados)) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND MONTH(FechaInicio) = @Mes AND YEAR(FechaInicio) = @Anio AND Estado = 'APROBADO'), 0) / 60.0 AS HorasAutorizadas,
                       ISNULL((SELECT COUNT(1) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND MONTH(FechaInicio) = @Mes AND YEAR(FechaInicio) = @Anio AND TipoNovedad = 'AUSENCIA_LABORAL'), 0) AS AusenciasLaborales,
                       ISNULL((SELECT COUNT(1) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND MONTH(FechaInicio) = @Mes AND YEAR(FechaInicio) = @Anio AND SubTipo = 'INACTIVIDAD_AUTO'), 0) AS AusenciasDetectadas,
                       ISNULL((SELECT SUM(MinutosSolicitados) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND MONTH(FechaInicio) = @Mes AND YEAR(FechaInicio) = @Anio), 0) AS MinutosConcedidos,
                       ISNULL((SELECT SUM(MinutosUtilizados) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND MONTH(FechaInicio) = @Mes AND YEAR(FechaInicio) = @Anio), 0) AS MinutosUtilizados,
                       ISNULL((SELECT SUM(DiferenciaMinutos) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND MONTH(FechaInicio) = @Mes AND YEAR(FechaInicio) = @Anio), 0) AS DiferenciaAcumulada,
                       -- Justificaciones
                       ISNULL((SELECT COUNT(1) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND MONTH(FechaInicio) = @Mes AND YEAR(FechaInicio) = @Anio AND Estado = 'PENDIENTE' AND TipoNovedad = 'JUSTIFICACION_ATRASO'), 0) AS JustificacionesPendientes,
                       ISNULL((SELECT COUNT(1) FROM Asistencia_Novedades WHERE UsuarioId = M.UsuarioId AND MONTH(FechaInicio) = @Mes AND YEAR(FechaInicio) = @Anio AND Estado = 'APROBADO' AND TipoNovedad = 'JUSTIFICACION_ATRASO'), 0) AS JustificacionesAprobadas
                FROM Asistencia_Marcaciones M
                LEFT JOIN Usuario U ON U.usu_secuencial = M.UsuarioId
                WHERE MONTH(M.Fecha) = @Mes AND YEAR(M.Fecha) = @Anio
                GROUP BY M.UsuarioId, " + ObtenerNombreUsuarioSql("U");
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.CommandTimeout = 120;
                    cmd.Parameters.AddWithValue("@Anio", anio);
                    cmd.Parameters.AddWithValue("@Mes", mes);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            return dt;
        }

        public static int EliminarFechasFinSemanaVencidas(DateTime fechaReferencia)
        {
            const string query = "DELETE FROM Asistencia_FechasFinSemanaPermitidas WHERE Fecha < @FechaReferencia";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@FechaReferencia", fechaReferencia.Date);
                conn.Open();
                return cmd.ExecuteNonQuery();
            }
        }
        public static Dictionary<string, int> ObtenerIndicadoresPersonal()
        {
            return ObtenerIndicadoresPersonal(null);
        }

        public static Dictionary<string, int> ObtenerIndicadoresPersonal(int? usuarioId)
        {
            var ind = new Dictionary<string, int>
            {
                { "Trabajando", 0 },
                { "Almuerzo", 0 },
                { "Permiso", 0 },
                { "VisitaClientes", 0 },
                { "Ausente", 0 },
                { "Total", 0 }
            };
            string query = @"
                ;WITH UsuariosActivos AS (
                    SELECT usu_secuencial AS UsuarioId
                    FROM Usuario
                    WHERE (usu_estado = 'A' OR usu_estado IS NULL)
                      AND (@UsuarioId IS NULL OR usu_secuencial = @UsuarioId)
                ),
                MarcacionHoy AS (
                    SELECT UsuarioId, HoraEntrada, HoraSalidaAlmuerzo, HoraEntradaAlmuerzo, HoraSalida
                    FROM Asistencia_Marcaciones
                    WHERE Fecha = @FechaHoy
                ),
                PermisosActivos AS (
                    SELECT DISTINCT UsuarioId
                    FROM Asistencia_Novedades
                    WHERE @Ahora BETWEEN FechaInicio AND FechaFin
                      AND Estado = 'APROBADO'
                      AND TipoNovedad IN ('PERMISO_HORA', 'PERMISO_DIA')
                ),
                VisitasActivas AS (
                    SELECT DISTINCT UsuarioId
                    FROM Asistencia_Novedades
                    WHERE @Ahora BETWEEN FechaInicio AND FechaFin
                      AND Estado IN ('REPORTE', 'APROBADO')
                      AND TipoNovedad = 'AUSENCIA_LABORAL'
                      AND (
                          UPPER(ISNULL(SubTipo, '')) LIKE '%VISITA%'
                          OR UPPER(ISNULL(SubTipo, '')) LIKE '%REUNION EXTERNA%'
                          OR UPPER(ISNULL(SubTipo, '')) LIKE '%GESTION LABORAL%'
                          OR UPPER(ISNULL(SubTipo, '')) LIKE '%CAPACITACION%'
                      )
                )
                SELECT
                    SUM(CASE
                        WHEN VA.UsuarioId IS NULL
                         AND PA.UsuarioId IS NULL
                         AND M.UsuarioId IS NOT NULL
                         AND M.HoraSalidaAlmuerzo IS NOT NULL
                         AND M.HoraEntradaAlmuerzo IS NULL
                         AND M.HoraSalida IS NULL
                        THEN 1 ELSE 0 END) AS Almuerzo,
                    SUM(CASE
                        WHEN VA.UsuarioId IS NULL
                         AND PA.UsuarioId IS NULL
                         AND M.UsuarioId IS NOT NULL
                         AND M.HoraEntrada IS NOT NULL
                         AND M.HoraSalida IS NULL
                         AND NOT (
                            M.HoraSalidaAlmuerzo IS NOT NULL
                            AND M.HoraEntradaAlmuerzo IS NULL
                            AND M.HoraSalida IS NULL
                         )
                        THEN 1 ELSE 0 END) AS Trabajando,
                    SUM(CASE WHEN VA.UsuarioId IS NULL AND PA.UsuarioId IS NOT NULL THEN 1 ELSE 0 END) AS ConPermiso,
                    SUM(CASE WHEN VA.UsuarioId IS NOT NULL THEN 1 ELSE 0 END) AS VisitaClientes,
                    COUNT(1) AS Total
                FROM UsuariosActivos UA
                LEFT JOIN MarcacionHoy M ON M.UsuarioId = UA.UsuarioId
                LEFT JOIN PermisosActivos PA ON PA.UsuarioId = UA.UsuarioId
                LEFT JOIN VisitasActivas VA ON VA.UsuarioId = UA.UsuarioId
            ";
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    DateTime ahora = ObtenerAhoraEcuador();
                    cmd.Parameters.AddWithValue("@Ahora", ahora);
                    cmd.Parameters.AddWithValue("@FechaHoy", ahora.Date);
                    cmd.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = (object)usuarioId ?? DBNull.Value;
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            ind["Trabajando"] = reader["Trabajando"] != DBNull.Value ? (int)reader["Trabajando"] : 0;
                            ind["Almuerzo"] = reader["Almuerzo"] != DBNull.Value ? (int)reader["Almuerzo"] : 0;
                            ind["Permiso"] = (int)reader["ConPermiso"];
                            ind["VisitaClientes"] = (int)reader["VisitaClientes"];
                            ind["Total"] = reader["Total"] != DBNull.Value ? (int)reader["Total"] : 0;
                            ind["Ausente"] = Math.Max(ind["Total"] - (ind["Trabajando"] + ind["Almuerzo"] + ind["Permiso"] + ind["VisitaClientes"]), 0);
                        }
                    }
                }
            }
            return ind;
        }
        #endregion
        #region SISTEMA DE AUDITORÍA (MÉTODOS INTERNOS)
        public static void RegistrarAuditoria(int usuarioId, string accion, string motivo, int? aprobadorId)
        {
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                RegistrarAuditoria(usuarioId, accion, motivo, aprobadorId, conn, null);
            }
        }
        public static void RegistrarAuditoria(int usuarioId, string accion, string motivo, int? aprobadorId, SqlConnection conn, SqlTransaction trans)
        {
            string query = @"
                INSERT INTO Asistencia_Auditoria (UsuarioId, FechaHora, AccionRealizada, Motivo, AprobadorId) 
                VALUES (@UsuarioId, GETDATE(), @Accion, @Motivo, @AprobadorId)";
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                if (trans != null) cmd.Transaction = trans;
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                cmd.Parameters.AddWithValue("@Accion", accion);
                cmd.Parameters.AddWithValue("@Motivo", (object)motivo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@AprobadorId", (object)aprobadorId ?? DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }
        #endregion
        #region GESTIÓN DE HORARIOS DE USUARIOS
        public static DataTable ObtenerUsuariosActivos()
        {
            string query = @"
                SELECT u.usu_secuencial, 
                       ISNULL(NULLIF(LTRIM(RTRIM(ISNULL(u.Apellidos, '') + ' ' + ISNULL(u.Nombres, ''))), ''), u.usu_nombre) AS NombreCompleto,
                       u.usu_userName,
                       ISNULL(t.descripcion, 'OTROS COLABORADORES') AS Area
                FROM Usuario u
                LEFT JOIN USUARIOTIPO t ON u.tipoUsuario = t.idTipoUsuario
                WHERE u.usu_estado = 'A' OR u.usu_estado IS NULL
                ORDER BY u.Apellidos, u.Nombres";
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                using (SqlDataAdapter da = new SqlDataAdapter(query, conn))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }
        public static DataTable ObtenerHorariosUsuario(int usuarioId)
        {
            string query = @"
                SELECT IdHorario, DiaSemana, HoraEntrada, HoraSalidaAlmuerzo, HoraEntradaAlmuerzo, HoraSalida,
                       CASE DiaSemana
                           WHEN 1 THEN 'Lunes'
                           WHEN 2 THEN 'Martes'
                           WHEN 3 THEN 'Miércoles'
                           WHEN 4 THEN 'Jueves'
                           WHEN 5 THEN 'Viernes'
                           WHEN 6 THEN 'Sábado'
                           WHEN 7 THEN 'Domingo'
                           ELSE 'Desconocido'
                       END AS NombreDia
                FROM Asistencia_Horarios
                WHERE UsuarioId = @UsuarioId
                ORDER BY DiaSemana";
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            return dt;
        }
        public static bool GuardarHorarioUsuario(int usuarioId, int diaSemana, TimeSpan entrada, TimeSpan? salidaAlm, TimeSpan? entradaAlm, TimeSpan salida)
        {
            string checkQuery = "SELECT COUNT(1) FROM Asistencia_Horarios WHERE UsuarioId = @UsuarioId AND DiaSemana = @DiaSemana";

            string insertQuery = @"
                INSERT INTO Asistencia_Horarios 
                (UsuarioId, DiaSemana, HoraEntrada, HoraSalidaAlmuerzo, HoraEntradaAlmuerzo, HoraSalida, PermiteFinSemana, FechaModificacion)
                VALUES 
                (@UsuarioId, @DiaSemana, @HoraEntrada, @HoraSalidaAlmuerzo, @HoraEntradaAlmuerzo, @HoraSalida, 0, GETDATE())";
            string updateQuery = @"
                UPDATE Asistencia_Horarios 
                SET HoraEntrada = @HoraEntrada, 
                    HoraSalidaAlmuerzo = @HoraSalidaAlmuerzo, 
                    HoraEntradaAlmuerzo = @HoraEntradaAlmuerzo, 
                    HoraSalida = @HoraSalida, 
                    PermiteFinSemana = 0,
                    FechaModificacion = GETDATE()
                WHERE UsuarioId = @UsuarioId AND DiaSemana = @DiaSemana";
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    try
                    {
                        int count = 0;
                        using (SqlCommand cmd = new SqlCommand(checkQuery, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                            cmd.Parameters.AddWithValue("@DiaSemana", diaSemana);
                            count = (int)cmd.ExecuteScalar();
                        }
                        string queryToExec = (count > 0) ? updateQuery : insertQuery;
                        using (SqlCommand cmd = new SqlCommand(queryToExec, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                            cmd.Parameters.AddWithValue("@DiaSemana", diaSemana);
                            cmd.Parameters.AddWithValue("@HoraEntrada", entrada);
                            cmd.Parameters.AddWithValue("@HoraSalidaAlmuerzo", (object)salidaAlm ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@HoraEntradaAlmuerzo", (object)entradaAlm ?? DBNull.Value);
                            cmd.Parameters.AddWithValue("@HoraSalida", salida);
                            cmd.ExecuteNonQuery();
                        }
                        // Log auditoría
                        string detalleAuditoria = $"CONFIG_HORARIO - Día Semana: {diaSemana}. Entrada: {entrada}, Salida: {salida}.";
                        RegistrarAuditoria(usuarioId, "CONFIG_HORARIO", detalleAuditoria, null, conn, trans);
                        trans.Commit();
                        return true;
                    }
                    catch (Exception)
                    {
                        trans.Rollback();
                        throw;
                    }
                }
            }
        }
        public static DataTable ObtenerFechasFinSemanaPermitidas()
        {
            string query = @"
                SELECT IdFechaFinSemana, Fecha,
                       " + ObtenerNombreDiaSql("Fecha") + @" AS NombreDia
                FROM Asistencia_FechasFinSemanaPermitidas
                ORDER BY Fecha DESC";
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlDataAdapter da = new SqlDataAdapter(query, conn))
            {
                da.Fill(dt);
            }
            return dt;
        }

        public static bool AgregarFechaFinSemanaPermitida(DateTime fecha, int registradoPorId)
        {
            if (fecha.DayOfWeek != DayOfWeek.Saturday)
                throw new Exception("Solo se pueden habilitar sábados.");

            const string query = @"
                IF NOT EXISTS (SELECT 1 FROM Asistencia_FechasFinSemanaPermitidas WHERE Fecha = @Fecha)
                BEGIN
                    INSERT INTO Asistencia_FechasFinSemanaPermitidas (Fecha, RegistradoPorId)
                    VALUES (@Fecha, @RegistradoPorId)
                END";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    using (SqlCommand cmd = new SqlCommand(query, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
                        cmd.Parameters.AddWithValue("@RegistradoPorId", registradoPorId);
                        cmd.ExecuteNonQuery();
                    }

                    RegistrarAuditoria(registradoPorId, "CONFIG_FIN_SEMANA", "Se habilitó timbre de fin de semana para " + fecha.ToString("yyyy-MM-dd") + ".", registradoPorId, conn, trans);
                    trans.Commit();
                    return true;
                }
            }
        }

        public static bool EliminarFechaFinSemanaPermitida(int idFechaFinSemana, int registradoPorId)
        {
            const string querySelect = "SELECT Fecha FROM Asistencia_FechasFinSemanaPermitidas WHERE IdFechaFinSemana = @Id";
            const string queryDelete = "DELETE FROM Asistencia_FechasFinSemanaPermitidas WHERE IdFechaFinSemana = @Id";
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    DateTime? fecha = null;
                    using (SqlCommand cmd = new SqlCommand(querySelect, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@Id", idFechaFinSemana);
                        object valor = cmd.ExecuteScalar();
                        if (valor != null && valor != DBNull.Value)
                            fecha = Convert.ToDateTime(valor);
                    }

                    using (SqlCommand cmd = new SqlCommand(queryDelete, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@Id", idFechaFinSemana);
                        cmd.ExecuteNonQuery();
                    }

                    if (fecha.HasValue)
                        RegistrarAuditoria(registradoPorId, "ELIMINAR_FIN_SEMANA", "Se retiró la habilitación de fin de semana para " + fecha.Value.ToString("yyyy-MM-dd") + ".", registradoPorId, conn, trans);

                    trans.Commit();
                    return true;
                }
            }
        }

        public static DataTable ObtenerSolicitudDetalle(int novedadId)
        {
            const string query = @"
                SELECT IdNovedad, UsuarioId, FechaInicio, FechaFin, TipoNovedad, SubTipo, MinutosSolicitados
                FROM Asistencia_Novedades
                WHERE IdNovedad = @IdNovedad";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@IdNovedad", novedadId);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static DataTable ObtenerFechasEntradaTempranaUsuario(int usuarioId)
        {
            string query = @"
                SELECT IdFechaEntradaTemprana, Fecha,
                       " + ObtenerNombreDiaSql("Fecha") + @" AS NombreDia
                FROM Asistencia_FechasEntradaTemprana
                WHERE UsuarioId = @UsuarioId
                ORDER BY Fecha DESC";
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                da.Fill(dt);
            }
            return dt;
        }

        public static bool AgregarFechaEntradaTemprana(int usuarioId, DateTime fecha, int registradoPorId)
        {
            const string query = @"
                IF NOT EXISTS (SELECT 1 FROM Asistencia_FechasEntradaTemprana WHERE UsuarioId = @UsuarioId AND Fecha = @Fecha)
                BEGIN
                    INSERT INTO Asistencia_FechasEntradaTemprana (UsuarioId, Fecha, RegistradoPorId)
                    VALUES (@UsuarioId, @Fecha, @RegistradoPorId)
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

                    RegistrarAuditoria(usuarioId, "CONFIG_ENTRADA_TEMPRANA", "Se habilitó entrada temprana para " + fecha.ToString("yyyy-MM-dd") + ".", registradoPorId, conn, trans);
                    trans.Commit();
                    return true;
                }
            }
        }

        public static bool EliminarFechaEntradaTemprana(int idFechaEntradaTemprana, int registradoPorId)
        {
            const string querySelect = "SELECT UsuarioId, Fecha FROM Asistencia_FechasEntradaTemprana WHERE IdFechaEntradaTemprana = @Id";
            const string queryDelete = "DELETE FROM Asistencia_FechasEntradaTemprana WHERE IdFechaEntradaTemprana = @Id";
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    int usuarioId = 0;
                    DateTime? fecha = null;
                    using (SqlCommand cmd = new SqlCommand(querySelect, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@Id", idFechaEntradaTemprana);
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
                        cmd.Parameters.AddWithValue("@Id", idFechaEntradaTemprana);
                        cmd.ExecuteNonQuery();
                    }

                    if (usuarioId > 0 && fecha.HasValue)
                        RegistrarAuditoria(usuarioId, "ELIMINAR_ENTRADA_TEMPRANA", "Se retiró entrada temprana para " + fecha.Value.ToString("yyyy-MM-dd") + ".", registradoPorId, conn, trans);

                    trans.Commit();
                    return true;
                }
            }
        }

        public static decimal? ObtenerSueldoUsuario(int usuarioId)
        {
            const string query = "SELECT TOP 1 Sueldo FROM Asistencia_ConfiguracionUsuario WHERE UsuarioId = @UsuarioId";
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                conn.Open();
                object valor = cmd.ExecuteScalar();
                if (valor == null || valor == DBNull.Value)
                    return null;

                return Convert.ToDecimal(valor);
            }
        }

        public static string ObtenerTipoHorarioUsuario(int usuarioId)
        {
            const string query = "SELECT TOP 1 TipoHorario FROM Asistencia_ConfiguracionUsuario WHERE UsuarioId = @UsuarioId";
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                conn.Open();
                object valor = cmd.ExecuteScalar();
                if (valor == null || valor == DBNull.Value)
                    return "REGULAR";

                return valor.ToString();
            }
        }

        public static bool GuardarConfiguracionUsuario(int usuarioId, decimal? sueldo, string tipoHorario, int modificadoPorId)
        {
            const string checkQuery = "SELECT COUNT(1) FROM Asistencia_ConfiguracionUsuario WHERE UsuarioId = @UsuarioId";
            const string insertQuery = @"
                INSERT INTO Asistencia_ConfiguracionUsuario (UsuarioId, Sueldo, TipoHorario, ModificadoPorId, FechaModificacion)
                VALUES (@UsuarioId, @Sueldo, @TipoHorario, @ModificadoPorId, GETDATE())";
            const string updateQuery = @"
                UPDATE Asistencia_ConfiguracionUsuario
                SET Sueldo = @Sueldo,
                    TipoHorario = @TipoHorario,
                    ModificadoPorId = @ModificadoPorId,
                    FechaModificacion = GETDATE()
                WHERE UsuarioId = @UsuarioId";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    int count;
                    using (SqlCommand cmd = new SqlCommand(checkQuery, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                        count = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (SqlCommand cmd = new SqlCommand(count > 0 ? updateQuery : insertQuery, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                        cmd.Parameters.AddWithValue("@Sueldo", (object)sueldo ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@TipoHorario", tipoHorario ?? "REGULAR");
                        cmd.Parameters.AddWithValue("@ModificadoPorId", modificadoPorId);
                        cmd.ExecuteNonQuery();
                    }

                    RegistrarAuditoria(usuarioId, "CONFIG_SUELDO", $"Se actualizó el sueldo base y tipo de horario ({tipoHorario}) del colaborador.", modificadoPorId, conn, trans);
                    trans.Commit();
                    return true;
                }
            }
        }

        public static DataTable ObtenerFechasHorarioEspecial(int usuarioId)
        {
            const string query = @"
                SELECT IdCalendario, Fecha, 
                       CASE ((DATEDIFF(DAY, '19000101', Fecha) % 7) + 1)
                           WHEN 1 THEN 'Lunes'
                           WHEN 2 THEN 'Martes'
                           WHEN 3 THEN 'Miercoles'
                           WHEN 4 THEN 'Jueves'
                           WHEN 5 THEN 'Viernes'
                           WHEN 6 THEN 'Sabado'
                           WHEN 7 THEN 'Domingo'
                       END AS NombreDia
                FROM Asistencia_HorarioEspecialCalendario
                WHERE UsuarioId = @UsuarioId
                ORDER BY Fecha";
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                conn.Open();
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }

        public static bool AgregarFechaHorarioEspecial(int usuarioId, DateTime fecha, int registradoPorId)
        {
            const string checkQuery = "SELECT COUNT(1) FROM Asistencia_HorarioEspecialCalendario WHERE UsuarioId = @UsuarioId AND Fecha = @Fecha";
            const string insertQuery = @"
                INSERT INTO Asistencia_HorarioEspecialCalendario (UsuarioId, Fecha, EsLaborable, FechaRegistro)
                VALUES (@UsuarioId, @Fecha, 1, GETDATE())";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    try
                    {
                        int count;
                        using (SqlCommand cmd = new SqlCommand(checkQuery, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                            cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
                            count = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        if (count == 0)
                        {
                            using (SqlCommand cmd = new SqlCommand(insertQuery, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                                cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
                                cmd.ExecuteNonQuery();
                            }
                            RegistrarAuditoria(usuarioId, "CONFIG_HORARIO_ESPECIAL", $"Se habilitó día laborable especial: {fecha:yyyy-MM-dd}.", registradoPorId, conn, trans);
                        }
                        trans.Commit();
                        return true;
                    }
                    catch (Exception)
                    {
                        trans.Rollback();
                        throw;
                    }
                }
            }
        }

        public static bool EliminarFechaHorarioEspecial(int idCalendario)
        {
            const string queryGet = "SELECT UsuarioId, Fecha FROM Asistencia_HorarioEspecialCalendario WHERE IdCalendario = @Id";
            const string queryDel = "DELETE FROM Asistencia_HorarioEspecialCalendario WHERE IdCalendario = @Id";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    try
                    {
                        int usuarioId = 0;
                        DateTime fecha = DateTime.MinValue;
                        using (SqlCommand cmd = new SqlCommand(queryGet, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@Id", idCalendario);
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    usuarioId = (int)reader["UsuarioId"];
                                    fecha = (DateTime)reader["Fecha"];
                                }
                            }
                        }

                        if (usuarioId > 0)
                        {
                            using (SqlCommand cmd = new SqlCommand(queryDel, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@Id", idCalendario);
                                cmd.ExecuteNonQuery();
                            }
                            RegistrarAuditoria(usuarioId, "ELIMINAR_HORARIO_ESPECIAL", $"Se retiró día laborable especial: {fecha:yyyy-MM-dd}.", null, conn, trans);
                        }
                        trans.Commit();
                        return true;
                    }
                    catch (Exception)
                    {
                        trans.Rollback();
                        throw;
                    }
                }
            }
        }

        public static bool GuardarDecisionDiaDescanso(int usuarioId, DateTime fecha, string decision)
        {
            const string query = @"
                UPDATE Asistencia_Marcaciones
                SET DecisionDiaDescanso = @Decision
                WHERE UsuarioId = @UsuarioId AND Fecha = @Fecha";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
                cmd.Parameters.AddWithValue("@Decision", (object)decision ?? DBNull.Value);
                conn.Open();
                return cmd.ExecuteNonQuery() > 0;
            }
        }
        public static bool EliminarHorarioUsuario(int idHorario)
        {
            string queryGet = "SELECT UsuarioId, DiaSemana FROM Asistencia_Horarios WHERE IdHorario = @IdHorario";
            string queryDel = "DELETE FROM Asistencia_Horarios WHERE IdHorario = @IdHorario";
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    try
                    {
                        int usuarioId = 0;
                        int diaSemana = 0;
                        using (SqlCommand cmd = new SqlCommand(queryGet, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@IdHorario", idHorario);
                            using (SqlDataReader reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    usuarioId = (int)reader["UsuarioId"];
                                    diaSemana = (int)reader["DiaSemana"];
                                }
                            }
                        }
                        if (usuarioId > 0)
                        {
                            using (SqlCommand cmd = new SqlCommand(queryDel, conn, trans))
                            {
                                cmd.Parameters.AddWithValue("@IdHorario", idHorario);
                                cmd.ExecuteNonQuery();
                            }
                            RegistrarAuditoria(usuarioId, "ELIMINAR_HORARIO", $"Horario eliminado para el día semana: {diaSemana}.", null, conn, trans);
                        }
                        trans.Commit();
                        return true;
                    }
                    catch (Exception)
                    {
                        trans.Rollback();
                        throw;
                    }
                }
            }
        }

        public static string ObtenerParametroGlobal(string clave)
        {
            const string query = "SELECT TOP 1 Valor FROM Asistencia_ParametrosGlobales WHERE Clave = @Clave";
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@Clave", clave);
                conn.Open();
                object valor = cmd.ExecuteScalar();
                if (valor == null || valor == DBNull.Value)
                    return null;

                return valor.ToString();
            }
        }

        public static bool GuardarParametroGlobal(string clave, string valor, int? modificadoPorId = null)
        {
            const string checkQuery = "SELECT COUNT(1) FROM Asistencia_ParametrosGlobales WHERE Clave = @Clave";
            const string insertQuery = @"
                INSERT INTO Asistencia_ParametrosGlobales (Clave, Valor, Descripcion, FechaModificacion)
                VALUES (@Clave, @Valor, @Clave, GETDATE())";
            const string updateQuery = @"
                UPDATE Asistencia_ParametrosGlobales
                SET Valor = @Valor,
                    FechaModificacion = GETDATE()
                WHERE Clave = @Clave";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    try
                    {
                        int count;
                        using (SqlCommand cmd = new SqlCommand(checkQuery, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@Clave", clave);
                            count = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        using (SqlCommand cmd = new SqlCommand(count > 0 ? updateQuery : insertQuery, conn, trans))
                        {
                            cmd.Parameters.AddWithValue("@Clave", clave);
                            cmd.Parameters.AddWithValue("@Valor", valor);
                            cmd.ExecuteNonQuery();
                        }

                        RegistrarAuditoria(modificadoPorId ?? 0, "CONFIG_PARAMETRO_GLOBAL", $"Se actualizó el parámetro global {clave} a {valor}.", modificadoPorId, conn, trans);
                        trans.Commit();
                        return true;
                    }
                    catch (Exception)
                    {
                        trans.Rollback();
                        throw;
                    }
                }
            }
        }

        public static DataTable ObtenerHorariosTodos()
        {
            const string query = "SELECT UsuarioId, DiaSemana, HoraEntrada, HoraSalidaAlmuerzo, HoraEntradaAlmuerzo, HoraSalida FROM Asistencia_Horarios";
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                conn.Open();
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }

        public static DataTable ObtenerHorariosEspecialesTodos()
        {
            const string query = "SELECT UsuarioId, Fecha FROM Asistencia_HorarioEspecialCalendario";
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                conn.Open();
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }

        public static DataTable ObtenerConfiguracionesUsuariosTodos()
        {
            const string query = "SELECT UsuarioId, Sueldo, TipoHorario FROM Asistencia_ConfiguracionUsuario";
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                conn.Open();
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }

        public static DataTable ObtenerMarcacionesRangoTodos(DateTime fechaInicio, DateTime fechaFin)
        {
            const string query = @"
                SELECT UsuarioId, Fecha, HoraEntrada, HoraSalidaAlmuerzo, HoraEntradaAlmuerzo, HoraSalida, EsFinSemanaAutorizado, DecisionDiaDescanso
                FROM Asistencia_Marcaciones
                WHERE Fecha BETWEEN @FechaInicio AND @FechaFin";
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@FechaInicio", fechaInicio.Date);
                cmd.Parameters.AddWithValue("@FechaFin", fechaFin.Date);
                conn.Open();
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }

        public static DataTable ObtenerMarcacionesUsuarioRango(int usuarioId, DateTime fechaInicio, DateTime fechaFin)
        {
            const string query = @"
                SELECT Fecha, HoraEntrada, HoraSalidaAlmuerzo, HoraEntradaAlmuerzo, HoraSalida, EsFinSemanaAutorizado, DecisionDiaDescanso
                FROM Asistencia_Marcaciones
                WHERE UsuarioId = @UsuarioId AND Fecha BETWEEN @FechaInicio AND @FechaFin
                ORDER BY Fecha";
            DataTable dt = new DataTable();
            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                cmd.Parameters.AddWithValue("@FechaInicio", fechaInicio.Date);
                cmd.Parameters.AddWithValue("@FechaFin", fechaFin.Date);
                conn.Open();
                using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }
        #endregion
    }
}
