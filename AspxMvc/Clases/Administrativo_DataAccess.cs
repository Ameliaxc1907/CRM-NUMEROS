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

        private static void AddNullableParameter(SqlCommand cmd, string parameterName, object value)
        {
            cmd.Parameters.AddWithValue(parameterName, value ?? DBNull.Value);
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
                    F.CentroCosto,
                    F.Cargo,
                    F.JefeInmediato,
                    F.CorreoCorporativo,
                    F.Telefono,
                    F.Celular,
                    F.TipoContrato,
                    F.FechaIngreso,
                    F.EstadoPersonal,
                    F.CedulaIdentidad,
                    F.Genero,
                    F.CiudadNacimiento,
                    F.Pais,
                    F.Provincia,
                    F.FechaNacimiento,
                    F.MesNacimiento,
                    F.EstadoCivil,
                    F.Direccion,
                    F.CorreoPersonal,
                    F.TipoSangre,
                    F.LicenciaConducir,
                    F.NombreConyuge,
                    F.Carga1Nombre, F.Carga1Genero, F.Carga1FechaNacimiento,
                    F.Carga2Nombre, F.Carga2Genero, F.Carga2FechaNacimiento,
                    F.Carga3Nombre, F.Carga3Genero, F.Carga3FechaNacimiento,
                    F.Carga4Nombre, F.Carga4Genero, F.Carga4FechaNacimiento,
                    F.Carga5Nombre, F.Carga5Genero, F.Carga5FechaNacimiento,
                    F.Carga6Nombre, F.Carga6Genero, F.Carga6FechaNacimiento,
                    F.NivelAcademico,
                    F.InstitucionAcademica,
                    F.CarreraAcademica,
                    F.TituloAcademico,
                    F.Curso1, F.Curso1Anio,
                    F.Curso2, F.Curso2Anio,
                    F.Curso3, F.Curso3Anio,
                    F.Curso4, F.Curso4Anio,
                    F.FechaSalida,
                    F.FechaRenovacionContrato,
                    F.SueldoReferencial,
                    F.Discapacidad,
                    F.TipoDiscapacidad,
                    F.PorcentajeDiscapacidad,
                    F.Enfermedades,
                    F.Memorandos,
                    F.ContactoEmergenciaNombre,
                    F.ContactoEmergenciaTelefono,
                    F.Banco,
                    F.NumeroCuenta,
                    F.TipoCuenta,
                    F.Observaciones,
                    ISNULL(C.Sueldo, F.SueldoReferencial) AS Sueldo,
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

        public static DataTable ObtenerDatosRolPagosUsuarios(DateTime fechaInicio, DateTime fechaFin)
        {
            string query = @"
                SELECT
                    U.usu_secuencial AS UsuarioId,
                    " + ObtenerNombreUsuarioSql("U") + @" AS NombreCompleto,
                    ISNULL(F.CedulaIdentidad, '') AS Cedula,
                    ISNULL(F.Cargo, '') AS Cargo,
                    ISNULL(F.Area, '') AS Departamento,
                    ISNULL(F.CentroCosto, '') AS CentroCosto,
                    ISNULL(F.Banco, '') AS Banco,
                    ISNULL(F.NumeroCuenta, '') AS NumeroCuenta,
                    ISNULL((
                        SELECT SUM(M.Valor)
                        FROM Administrativo_Multas M
                        WHERE M.UsuarioId = U.usu_secuencial
                          AND M.Fecha BETWEEN @FechaInicio AND @FechaFin
                    ), 0) AS MultasRegistradasPeriodo
                FROM Usuario U
                LEFT JOIN Administrativo_FichaPersonal F ON F.UsuarioId = U.usu_secuencial
                WHERE U.usu_estado = 'A' OR U.usu_estado IS NULL
                ORDER BY U.Apellidos, U.Nombres";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@FechaInicio", fechaInicio.Date);
                cmd.Parameters.AddWithValue("@FechaFin", fechaFin.Date);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static bool GuardarDatosRolPagoEmpleado(
            int usuarioId,
            string centroCosto,
            string banco,
            string numeroCuenta,
            int actualizadoPorId)
        {
            const string checkQuery = "SELECT COUNT(1) FROM Administrativo_FichaPersonal WHERE UsuarioId = @UsuarioId";
            const string insertQuery = @"
                INSERT INTO Administrativo_FichaPersonal
                (UsuarioId, CentroCosto, Banco, NumeroCuenta, ActualizadoPorId, FechaActualizacion)
                VALUES
                (@UsuarioId, @CentroCosto, @Banco, @NumeroCuenta, @ActualizadoPorId, GETDATE())";
            const string updateQuery = @"
                UPDATE Administrativo_FichaPersonal
                SET CentroCosto = @CentroCosto,
                    Banco = @Banco,
                    NumeroCuenta = @NumeroCuenta,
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
                        AddNullableParameter(cmd, "@CentroCosto", centroCosto);
                        AddNullableParameter(cmd, "@Banco", banco);
                        AddNullableParameter(cmd, "@NumeroCuenta", numeroCuenta);
                        cmd.Parameters.AddWithValue("@ActualizadoPorId", actualizadoPorId);
                        cmd.ExecuteNonQuery();
                    }

                    RegistrarAuditoria(usuarioId, "CONFIG_DATOS_ROL_PAGO", "Se actualizaron centro de costo y datos bancarios para rol de pagos.", actualizadoPorId, conn, trans);
                    trans.Commit();
                    return true;
                }
            }
        }

        public static DataTable ObtenerAjustesRolPago(DateTime periodoInicio, DateTime periodoFin)
        {
            const string query = @"
                SELECT
                    UsuarioId,
                    PeriodoInicio,
                    PeriodoFin,
                    FechaRegistro,
                    Alimentacion,
                    BonoIncentivo,
                    Anticipo,
                    DescuentosVarios,
                    OtrosDescuentos,
                    PrestamoEmpleado
                FROM Administrativo_RolPagoAjuste
                WHERE PeriodoInicio = @PeriodoInicio
                  AND PeriodoFin = @PeriodoFin";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@PeriodoInicio", periodoInicio.Date);
                cmd.Parameters.AddWithValue("@PeriodoFin", periodoFin.Date);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static DataTable ObtenerAjusteRolPagoUsuario(int usuarioId, DateTime periodoInicio, DateTime periodoFin)
        {
            const string query = @"
                SELECT TOP 1
                    UsuarioId,
                    PeriodoInicio,
                    PeriodoFin,
                    FechaRegistro,
                    Alimentacion,
                    BonoIncentivo,
                    Anticipo,
                    DescuentosVarios,
                    OtrosDescuentos,
                    PrestamoEmpleado
                FROM Administrativo_RolPagoAjuste
                WHERE UsuarioId = @UsuarioId
                  AND PeriodoInicio = @PeriodoInicio
                  AND PeriodoFin = @PeriodoFin";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                cmd.Parameters.AddWithValue("@PeriodoInicio", periodoInicio.Date);
                cmd.Parameters.AddWithValue("@PeriodoFin", periodoFin.Date);
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static bool GuardarAjusteRolPago(
            int usuarioId,
            DateTime periodoInicio,
            DateTime periodoFin,
            decimal alimentacion,
            decimal bonoIncentivo,
            decimal anticipo,
            decimal descuentosVarios,
            decimal otrosDescuentos,
            decimal prestamoEmpleado,
            int actualizadoPorId)
        {
            const string checkQuery = @"
                SELECT COUNT(1)
                FROM Administrativo_RolPagoAjuste
                WHERE UsuarioId = @UsuarioId
                  AND PeriodoInicio = @PeriodoInicio
                  AND PeriodoFin = @PeriodoFin";
            const string insertQuery = @"
                INSERT INTO Administrativo_RolPagoAjuste
                (UsuarioId, PeriodoInicio, PeriodoFin, FechaRegistro, Alimentacion, BonoIncentivo, Anticipo, DescuentosVarios, OtrosDescuentos, PrestamoEmpleado, ActualizadoPorId, FechaActualizacion)
                VALUES
                (@UsuarioId, @PeriodoInicio, @PeriodoFin, GETDATE(), @Alimentacion, @BonoIncentivo, @Anticipo, @DescuentosVarios, @OtrosDescuentos, @PrestamoEmpleado, @ActualizadoPorId, GETDATE())";
            const string updateQuery = @"
                UPDATE Administrativo_RolPagoAjuste
                SET Alimentacion = @Alimentacion,
                    BonoIncentivo = @BonoIncentivo,
                    Anticipo = @Anticipo,
                    DescuentosVarios = @DescuentosVarios,
                    OtrosDescuentos = @OtrosDescuentos,
                    PrestamoEmpleado = @PrestamoEmpleado,
                    ActualizadoPorId = @ActualizadoPorId,
                    FechaActualizacion = GETDATE()
                WHERE UsuarioId = @UsuarioId
                  AND PeriodoInicio = @PeriodoInicio
                  AND PeriodoFin = @PeriodoFin";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    int existe;
                    using (SqlCommand cmd = new SqlCommand(checkQuery, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                        cmd.Parameters.AddWithValue("@PeriodoInicio", periodoInicio.Date);
                        cmd.Parameters.AddWithValue("@PeriodoFin", periodoFin.Date);
                        existe = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (SqlCommand cmd = new SqlCommand(existe > 0 ? updateQuery : insertQuery, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                        cmd.Parameters.AddWithValue("@PeriodoInicio", periodoInicio.Date);
                        cmd.Parameters.AddWithValue("@PeriodoFin", periodoFin.Date);
                        cmd.Parameters.AddWithValue("@Alimentacion", alimentacion);
                        cmd.Parameters.AddWithValue("@BonoIncentivo", bonoIncentivo);
                        cmd.Parameters.AddWithValue("@Anticipo", anticipo);
                        cmd.Parameters.AddWithValue("@DescuentosVarios", descuentosVarios);
                        cmd.Parameters.AddWithValue("@OtrosDescuentos", otrosDescuentos);
                        cmd.Parameters.AddWithValue("@PrestamoEmpleado", prestamoEmpleado);
                        cmd.Parameters.AddWithValue("@ActualizadoPorId", actualizadoPorId);
                        cmd.ExecuteNonQuery();
                    }

                    RegistrarAuditoria(usuarioId, "CONFIG_AJUSTE_ROL_PAGO", "Se actualizaron rubros manuales del rol de pagos.", actualizadoPorId, conn, trans);
                    trans.Commit();
                    return true;
                }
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

        public static bool GuardarFichaPersonalComplementaria(
            int usuarioId,
            string estadoPersonal,
            string cedulaIdentidad,
            string genero,
            string ciudadNacimiento,
            string pais,
            string provincia,
            DateTime? fechaNacimiento,
            int? mesNacimiento,
            string estadoCivil,
            string direccion,
            string correoPersonal,
            string tipoSangre,
            string licenciaConducir,
            string nombreConyuge,
            string carga1Nombre,
            string carga1Genero,
            DateTime? carga1FechaNacimiento,
            string carga2Nombre,
            string carga2Genero,
            DateTime? carga2FechaNacimiento,
            string carga3Nombre,
            string carga3Genero,
            DateTime? carga3FechaNacimiento,
            string carga4Nombre,
            string carga4Genero,
            DateTime? carga4FechaNacimiento,
            string carga5Nombre,
            string carga5Genero,
            DateTime? carga5FechaNacimiento,
            string carga6Nombre,
            string carga6Genero,
            DateTime? carga6FechaNacimiento,
            string nivelAcademico,
            string institucionAcademica,
            string carreraAcademica,
            string tituloAcademico,
            string curso1,
            int? curso1Anio,
            string curso2,
            int? curso2Anio,
            string curso3,
            int? curso3Anio,
            string curso4,
            int? curso4Anio,
            DateTime? fechaSalida,
            DateTime? fechaRenovacionContrato,
            decimal? sueldoReferencial,
            string discapacidad,
            string tipoDiscapacidad,
            decimal? porcentajeDiscapacidad,
            string enfermedades,
            string memorandos,
            string contactoEmergenciaNombre,
            string contactoEmergenciaTelefono,
            string banco,
            string numeroCuenta,
            string tipoCuenta,
            int actualizadoPorId)
        {
            const string query = @"
                UPDATE Administrativo_FichaPersonal
                SET EstadoPersonal = @EstadoPersonal,
                    CedulaIdentidad = @CedulaIdentidad,
                    Genero = @Genero,
                    CiudadNacimiento = @CiudadNacimiento,
                    Pais = @Pais,
                    Provincia = @Provincia,
                    FechaNacimiento = @FechaNacimiento,
                    MesNacimiento = @MesNacimiento,
                    EstadoCivil = @EstadoCivil,
                    Direccion = @Direccion,
                    CorreoPersonal = @CorreoPersonal,
                    TipoSangre = @TipoSangre,
                    LicenciaConducir = @LicenciaConducir,
                    NombreConyuge = @NombreConyuge,
                    Carga1Nombre = @Carga1Nombre,
                    Carga1Genero = @Carga1Genero,
                    Carga1FechaNacimiento = @Carga1FechaNacimiento,
                    Carga2Nombre = @Carga2Nombre,
                    Carga2Genero = @Carga2Genero,
                    Carga2FechaNacimiento = @Carga2FechaNacimiento,
                    Carga3Nombre = @Carga3Nombre,
                    Carga3Genero = @Carga3Genero,
                    Carga3FechaNacimiento = @Carga3FechaNacimiento,
                    Carga4Nombre = @Carga4Nombre,
                    Carga4Genero = @Carga4Genero,
                    Carga4FechaNacimiento = @Carga4FechaNacimiento,
                    Carga5Nombre = @Carga5Nombre,
                    Carga5Genero = @Carga5Genero,
                    Carga5FechaNacimiento = @Carga5FechaNacimiento,
                    Carga6Nombre = @Carga6Nombre,
                    Carga6Genero = @Carga6Genero,
                    Carga6FechaNacimiento = @Carga6FechaNacimiento,
                    NivelAcademico = @NivelAcademico,
                    InstitucionAcademica = @InstitucionAcademica,
                    CarreraAcademica = @CarreraAcademica,
                    TituloAcademico = @TituloAcademico,
                    Curso1 = @Curso1,
                    Curso1Anio = @Curso1Anio,
                    Curso2 = @Curso2,
                    Curso2Anio = @Curso2Anio,
                    Curso3 = @Curso3,
                    Curso3Anio = @Curso3Anio,
                    Curso4 = @Curso4,
                    Curso4Anio = @Curso4Anio,
                    FechaSalida = @FechaSalida,
                    FechaRenovacionContrato = @FechaRenovacionContrato,
                    SueldoReferencial = @SueldoReferencial,
                    Discapacidad = @Discapacidad,
                    TipoDiscapacidad = @TipoDiscapacidad,
                    PorcentajeDiscapacidad = @PorcentajeDiscapacidad,
                    Enfermedades = @Enfermedades,
                    Memorandos = @Memorandos,
                    ContactoEmergenciaNombre = @ContactoEmergenciaNombre,
                    ContactoEmergenciaTelefono = @ContactoEmergenciaTelefono,
                    Banco = @Banco,
                    NumeroCuenta = @NumeroCuenta,
                    TipoCuenta = @TipoCuenta,
                    ActualizadoPorId = @ActualizadoPorId,
                    FechaActualizacion = GETDATE()
                WHERE UsuarioId = @UsuarioId";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            {
                cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                AddNullableParameter(cmd, "@EstadoPersonal", estadoPersonal);
                AddNullableParameter(cmd, "@CedulaIdentidad", cedulaIdentidad);
                AddNullableParameter(cmd, "@Genero", genero);
                AddNullableParameter(cmd, "@CiudadNacimiento", ciudadNacimiento);
                AddNullableParameter(cmd, "@Pais", pais);
                AddNullableParameter(cmd, "@Provincia", provincia);
                AddNullableParameter(cmd, "@FechaNacimiento", fechaNacimiento);
                AddNullableParameter(cmd, "@MesNacimiento", mesNacimiento);
                AddNullableParameter(cmd, "@EstadoCivil", estadoCivil);
                AddNullableParameter(cmd, "@Direccion", direccion);
                AddNullableParameter(cmd, "@CorreoPersonal", correoPersonal);
                AddNullableParameter(cmd, "@TipoSangre", tipoSangre);
                AddNullableParameter(cmd, "@LicenciaConducir", licenciaConducir);
                AddNullableParameter(cmd, "@NombreConyuge", nombreConyuge);
                AddNullableParameter(cmd, "@Carga1Nombre", carga1Nombre);
                AddNullableParameter(cmd, "@Carga1Genero", carga1Genero);
                AddNullableParameter(cmd, "@Carga1FechaNacimiento", carga1FechaNacimiento);
                AddNullableParameter(cmd, "@Carga2Nombre", carga2Nombre);
                AddNullableParameter(cmd, "@Carga2Genero", carga2Genero);
                AddNullableParameter(cmd, "@Carga2FechaNacimiento", carga2FechaNacimiento);
                AddNullableParameter(cmd, "@Carga3Nombre", carga3Nombre);
                AddNullableParameter(cmd, "@Carga3Genero", carga3Genero);
                AddNullableParameter(cmd, "@Carga3FechaNacimiento", carga3FechaNacimiento);
                AddNullableParameter(cmd, "@Carga4Nombre", carga4Nombre);
                AddNullableParameter(cmd, "@Carga4Genero", carga4Genero);
                AddNullableParameter(cmd, "@Carga4FechaNacimiento", carga4FechaNacimiento);
                AddNullableParameter(cmd, "@Carga5Nombre", carga5Nombre);
                AddNullableParameter(cmd, "@Carga5Genero", carga5Genero);
                AddNullableParameter(cmd, "@Carga5FechaNacimiento", carga5FechaNacimiento);
                AddNullableParameter(cmd, "@Carga6Nombre", carga6Nombre);
                AddNullableParameter(cmd, "@Carga6Genero", carga6Genero);
                AddNullableParameter(cmd, "@Carga6FechaNacimiento", carga6FechaNacimiento);
                AddNullableParameter(cmd, "@NivelAcademico", nivelAcademico);
                AddNullableParameter(cmd, "@InstitucionAcademica", institucionAcademica);
                AddNullableParameter(cmd, "@CarreraAcademica", carreraAcademica);
                AddNullableParameter(cmd, "@TituloAcademico", tituloAcademico);
                AddNullableParameter(cmd, "@Curso1", curso1);
                AddNullableParameter(cmd, "@Curso1Anio", curso1Anio);
                AddNullableParameter(cmd, "@Curso2", curso2);
                AddNullableParameter(cmd, "@Curso2Anio", curso2Anio);
                AddNullableParameter(cmd, "@Curso3", curso3);
                AddNullableParameter(cmd, "@Curso3Anio", curso3Anio);
                AddNullableParameter(cmd, "@Curso4", curso4);
                AddNullableParameter(cmd, "@Curso4Anio", curso4Anio);
                AddNullableParameter(cmd, "@FechaSalida", fechaSalida);
                AddNullableParameter(cmd, "@FechaRenovacionContrato", fechaRenovacionContrato);
                AddNullableParameter(cmd, "@SueldoReferencial", sueldoReferencial);
                AddNullableParameter(cmd, "@Discapacidad", discapacidad);
                AddNullableParameter(cmd, "@TipoDiscapacidad", tipoDiscapacidad);
                AddNullableParameter(cmd, "@PorcentajeDiscapacidad", porcentajeDiscapacidad);
                AddNullableParameter(cmd, "@Enfermedades", enfermedades);
                AddNullableParameter(cmd, "@Memorandos", memorandos);
                AddNullableParameter(cmd, "@ContactoEmergenciaNombre", contactoEmergenciaNombre);
                AddNullableParameter(cmd, "@ContactoEmergenciaTelefono", contactoEmergenciaTelefono);
                AddNullableParameter(cmd, "@Banco", banco);
                AddNullableParameter(cmd, "@NumeroCuenta", numeroCuenta);
                AddNullableParameter(cmd, "@TipoCuenta", tipoCuenta);
                cmd.Parameters.AddWithValue("@ActualizadoPorId", actualizadoPorId);
                conn.Open();
                return cmd.ExecuteNonQuery() > 0;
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
                    ISNULL(FechaInicio, Fecha) AS FechaInicio,
                    FechaRetorno,
                    DiasSolicitados,
                    HorasSolicitadas,
                    ISNULL(EstadoSolicitud, 'APROBADA') AS EstadoSolicitud,
                    ISNULL(Observacion, '') AS Observacion,
                    ISNULL(AutorizadoSinSaldo, 0) AS AutorizadoSinSaldo,
                    ISNULL(PeriodoInicio, FechaInicio) AS PeriodoInicio,
                    ISNULL(PeriodoFin, FechaRetorno) AS PeriodoFin,
                    DiasDisponiblesPeriodo,
                    DiasTomadosPeriodo,
                    SaldoAcumulado,
                    " + ObtenerNombreDiaSql("ISNULL(FechaInicio, Fecha)") + @" AS NombreDia
                FROM Administrativo_Vacaciones
                WHERE UsuarioId = @UsuarioId
                ORDER BY ISNULL(FechaInicio, Fecha) DESC, IdVacacion DESC";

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

        public static bool GuardarSolicitudVacacion(
            int usuarioId,
            DateTime fechaInicio,
            DateTime fechaRetorno,
            decimal diasSolicitados,
            decimal? horasSolicitadas,
            string observacion,
            string estadoSolicitud,
            bool autorizadoSinSaldo,
            DateTime? periodoInicio,
            DateTime? periodoFin,
            decimal? diasDisponiblesPeriodo,
            decimal? diasTomadosPeriodo,
            decimal? saldoAcumulado,
            int registradoPorId)
        {
            const string query = @"
                INSERT INTO Administrativo_Vacaciones
                (
                    UsuarioId, Fecha, FechaInicio, FechaRetorno, DiasSolicitados, HorasSolicitadas, Observacion,
                    EstadoSolicitud, EsPorHoras, AutorizadoSinSaldo, PeriodoInicio, PeriodoFin,
                    DiasDisponiblesPeriodo, DiasTomadosPeriodo, SaldoAcumulado, RegistradoPorId, FechaRegistro
                )
                VALUES
                (
                    @UsuarioId, @Fecha, @FechaInicio, @FechaRetorno, @DiasSolicitados, @HorasSolicitadas, @Observacion,
                    @EstadoSolicitud, @EsPorHoras, @AutorizadoSinSaldo, @PeriodoInicio, @PeriodoFin,
                    @DiasDisponiblesPeriodo, @DiasTomadosPeriodo, @SaldoAcumulado, @RegistradoPorId, GETDATE()
                )";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    using (SqlCommand cmd = new SqlCommand(query, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                        cmd.Parameters.AddWithValue("@Fecha", fechaInicio.Date);
                        cmd.Parameters.AddWithValue("@FechaInicio", fechaInicio.Date);
                        cmd.Parameters.AddWithValue("@FechaRetorno", fechaRetorno.Date);
                        cmd.Parameters.AddWithValue("@DiasSolicitados", diasSolicitados);
                        AddNullableParameter(cmd, "@HorasSolicitadas", horasSolicitadas);
                        AddNullableParameter(cmd, "@Observacion", observacion);
                        cmd.Parameters.AddWithValue("@EstadoSolicitud", string.IsNullOrWhiteSpace(estadoSolicitud) ? "PENDIENTE" : estadoSolicitud);
                        cmd.Parameters.AddWithValue("@EsPorHoras", horasSolicitadas.HasValue && horasSolicitadas.Value > 0m);
                        cmd.Parameters.AddWithValue("@AutorizadoSinSaldo", autorizadoSinSaldo);
                        AddNullableParameter(cmd, "@PeriodoInicio", periodoInicio);
                        AddNullableParameter(cmd, "@PeriodoFin", periodoFin);
                        AddNullableParameter(cmd, "@DiasDisponiblesPeriodo", diasDisponiblesPeriodo);
                        AddNullableParameter(cmd, "@DiasTomadosPeriodo", diasTomadosPeriodo);
                        AddNullableParameter(cmd, "@SaldoAcumulado", saldoAcumulado);
                        cmd.Parameters.AddWithValue("@RegistradoPorId", registradoPorId);
                        cmd.ExecuteNonQuery();
                    }

                    RegistrarAuditoria(usuarioId, "SOLICITUD_VACACION", "Solicitud registrada desde " + fechaInicio.ToString("yyyy-MM-dd") + " hasta " + fechaRetorno.ToString("yyyy-MM-dd") + ".", registradoPorId, conn, trans);
                    trans.Commit();
                    return true;
                }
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
                    ISNULL(C.Nombre, V.TipoPrenda) AS TipoPrenda,
                    ISNULL(V.EstadoPrenda, '') AS EstadoPrenda,
                    ISNULL(V.DiaUso, C.DiaUso) AS DiaUso,
                    V.DurabilidadMeses,
                    V.FechaInicio,
                    V.FechaRenovacion,
                    ISNULL(V.EstadoRenovacion, '') AS EstadoRenovacion,
                    ISNULL(V.Cantidad, 0) AS Cantidad,
                    ISNULL(V.ValorUnitario, 0) AS ValorUnitario,
                    (ISNULL(V.Cantidad, 0) * ISNULL(V.ValorUnitario, 0)) AS TotalLinea,
                    ISNULL(V.Anticipo, 0) AS Anticipo,
                    ((ISNULL(V.Cantidad, 0) * ISNULL(V.ValorUnitario, 0)) - ISNULL(V.Anticipo, 0)) AS SaldoPendiente,
                    ISNULL(V.Talla, '') AS Talla,
                    ISNULL(V.PedidoNuevo, 0) AS PedidoNuevo,
                    ISNULL(V.Cotizacion, '') AS Cotizacion,
                    ISNULL(V.Observacion, '') AS Observacion
                FROM Administrativo_Vestimenta V
                LEFT JOIN Administrativo_UniformeCatalogo C ON C.IdUniformeCatalogo = V.CatalogoId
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

        public static DataTable ObtenerVestimentaUsuarios(IEnumerable<int> usuarioIds)
        {
            StringBuilder query = new StringBuilder(@"
                SELECT
                    V.IdVestimenta,
                    V.FechaRegistro,
                    " + ObtenerNombreUsuarioSql("U") + @" AS NombreUsuario,
                    ISNULL(C.Nombre, V.TipoPrenda) AS TipoPrenda,
                    ISNULL(V.EstadoPrenda, '') AS EstadoPrenda,
                    ISNULL(V.DiaUso, C.DiaUso) AS DiaUso,
                    V.DurabilidadMeses,
                    V.FechaInicio,
                    V.FechaRenovacion,
                    ISNULL(V.EstadoRenovacion, '') AS EstadoRenovacion,
                    ISNULL(V.Cantidad, 0) AS Cantidad,
                    ISNULL(V.ValorUnitario, 0) AS ValorUnitario,
                    (ISNULL(V.Cantidad, 0) * ISNULL(V.ValorUnitario, 0)) AS TotalLinea,
                    ISNULL(V.Anticipo, 0) AS Anticipo,
                    ((ISNULL(V.Cantidad, 0) * ISNULL(V.ValorUnitario, 0)) - ISNULL(V.Anticipo, 0)) AS SaldoPendiente,
                    ISNULL(V.Talla, '') AS Talla,
                    ISNULL(V.PedidoNuevo, 0) AS PedidoNuevo,
                    ISNULL(V.Cotizacion, '') AS Cotizacion,
                    ISNULL(V.Observacion, '') AS Observacion
                FROM Administrativo_Vestimenta V
                INNER JOIN Usuario U ON U.usu_secuencial = V.UsuarioId
                LEFT JOIN Administrativo_UniformeCatalogo C ON C.IdUniformeCatalogo = V.CatalogoId");

            List<int> ids = new List<int>();
            if (usuarioIds != null)
            {
                foreach (int usuarioId in usuarioIds)
                {
                    if (usuarioId > 0 && !ids.Contains(usuarioId))
                        ids.Add(usuarioId);
                }
            }

            if (ids.Count > 0)
            {
                query.Append(" WHERE V.UsuarioId IN (");
                for (int i = 0; i < ids.Count; i++)
                {
                    if (i > 0)
                        query.Append(", ");

                    query.Append("@UsuarioId").Append(i);
                }
                query.Append(")");
            }

            query.Append(" ORDER BY V.FechaRegistro DESC, V.IdVestimenta DESC");

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query.ToString(), conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    cmd.Parameters.AddWithValue("@UsuarioId" + i, ids[i]);
                }

                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static DataTable ObtenerCatalogoUniformes()
        {
            const string query = @"
                SELECT IdUniformeCatalogo, Nombre, ISNULL(DiaUso, '') AS DiaUso
                FROM Administrativo_UniformeCatalogo
                WHERE Activo = 1
                ORDER BY Nombre";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlDataAdapter da = new SqlDataAdapter(query, conn))
            {
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static bool GuardarVestimentaDetalle(
            int usuarioId,
            int? catalogoId,
            string tipoPrenda,
            string estadoPrenda,
            string diaUso,
            int? durabilidadMeses,
            DateTime? fechaInicio,
            DateTime? fechaRenovacion,
            string estadoRenovacion,
            bool pedidoNuevo,
            string cotizacion,
            int? cantidad,
            decimal? valorUnitario,
            decimal? anticipo,
            string talla,
            string observacion,
            int registradoPorId)
        {
            const string query = @"
                INSERT INTO Administrativo_Vestimenta
                (
                    UsuarioId, FechaRegistro, Observacion, RegistradoPorId, FechaCreacion, CatalogoId, TipoPrenda, EstadoPrenda,
                    DiaUso, DurabilidadMeses, FechaInicio, FechaRenovacion, EstadoRenovacion, PedidoNuevo, Cotizacion,
                    Cantidad, ValorUnitario, Anticipo, Talla
                )
                VALUES
                (
                    @UsuarioId, CAST(GETDATE() AS DATE), @Observacion, @RegistradoPorId, GETDATE(), @CatalogoId, @TipoPrenda, @EstadoPrenda,
                    @DiaUso, @DurabilidadMeses, @FechaInicio, @FechaRenovacion, @EstadoRenovacion, @PedidoNuevo, @Cotizacion,
                    @Cantidad, @ValorUnitario, @Anticipo, @Talla
                )";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    using (SqlCommand cmd = new SqlCommand(query, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@UsuarioId", usuarioId);
                        AddNullableParameter(cmd, "@Observacion", observacion);
                        cmd.Parameters.AddWithValue("@RegistradoPorId", registradoPorId);
                        AddNullableParameter(cmd, "@CatalogoId", catalogoId);
                        AddNullableParameter(cmd, "@TipoPrenda", tipoPrenda);
                        AddNullableParameter(cmd, "@EstadoPrenda", estadoPrenda);
                        AddNullableParameter(cmd, "@DiaUso", diaUso);
                        AddNullableParameter(cmd, "@DurabilidadMeses", durabilidadMeses);
                        AddNullableParameter(cmd, "@FechaInicio", fechaInicio);
                        AddNullableParameter(cmd, "@FechaRenovacion", fechaRenovacion);
                        AddNullableParameter(cmd, "@EstadoRenovacion", estadoRenovacion);
                        cmd.Parameters.AddWithValue("@PedidoNuevo", pedidoNuevo);
                        AddNullableParameter(cmd, "@Cotizacion", cotizacion);
                        AddNullableParameter(cmd, "@Cantidad", cantidad);
                        AddNullableParameter(cmd, "@ValorUnitario", valorUnitario);
                        AddNullableParameter(cmd, "@Anticipo", anticipo);
                        AddNullableParameter(cmd, "@Talla", talla);
                        cmd.ExecuteNonQuery();
                    }

                    RegistrarAuditoria(usuarioId, "REGISTRO_VESTIMENTA", "Se registró una asignación de uniformes.", registradoPorId, conn, trans);
                    trans.Commit();
                    return true;
                }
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
                    (SELECT COUNT(1) FROM Administrativo_Vacaciones WHERE YEAR(ISNULL(FechaInicio, Fecha)) = @Anio AND MONTH(ISNULL(FechaInicio, Fecha)) = @Mes AND ISNULL(EstadoSolicitud, 'APROBADA') <> 'ANULADA') AS VacacionesMes,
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
                    M.UsuarioId,
                    " + ObtenerNombreUsuarioSql("U") + @" AS NombreUsuario,
                    COUNT(1) AS TotalMultas,
                    ISNULL(SUM(M.Valor), 0) AS ValorAcumulado
                FROM Administrativo_Multas M
                INNER JOIN Usuario U ON U.usu_secuencial = M.UsuarioId
                WHERE YEAR(M.Fecha) = @Anio AND MONTH(M.Fecha) = @Mes
                GROUP BY M.UsuarioId, " + ObtenerNombreUsuarioSql("U") + @"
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
                    V.UsuarioId,
                    ISNULL(V.FechaInicio, V.Fecha) AS Fecha,
                    V.FechaInicio,
                    V.FechaRetorno,
                    ISNULL(V.EstadoSolicitud, 'APROBADA') AS EstadoSolicitud,
                    " + ObtenerNombreUsuarioSql("U") + @" AS NombreUsuario
                FROM Administrativo_Vacaciones V
                INNER JOIN Usuario U ON U.usu_secuencial = V.UsuarioId
                WHERE YEAR(ISNULL(V.FechaInicio, V.Fecha)) = @Anio AND MONTH(ISNULL(V.FechaInicio, V.Fecha)) = @Mes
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

        public static DataTable ObtenerEventosPersonalDashboard()
        {
            string query = @"
                SELECT
                    U.usu_secuencial AS UsuarioId,
                    " + ObtenerNombreUsuarioSql("U") + @" AS NombreUsuario,
                    F.Area,
                    F.Cargo,
                    F.FechaNacimiento,
                    F.FechaRenovacionContrato,
                    F.FechaSalida
                FROM Usuario U
                LEFT JOIN Administrativo_FichaPersonal F ON F.UsuarioId = U.usu_secuencial
                WHERE U.usu_estado = 'A' OR U.usu_estado IS NULL
                ORDER BY NombreUsuario";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static DataTable ObtenerEventosAdministrativos()
        {
            const string query = @"
                SELECT IdEvento, TipoEvento, Fecha, Motivo
                FROM Administrativo_Eventos
                ORDER BY Fecha DESC, IdEvento DESC";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlDataAdapter da = new SqlDataAdapter(query, conn))
            {
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static DataTable ObtenerEventosAdministrativosDashboard(DateTime fechaDesde, int diasRango)
        {
            const string query = @"
                SELECT IdEvento, TipoEvento, Fecha, Motivo
                FROM Administrativo_Eventos
                WHERE Fecha >= @FechaDesde AND Fecha <= @FechaHasta
                ORDER BY Fecha, IdEvento";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            using (SqlCommand cmd = new SqlCommand(query, conn))
            using (SqlDataAdapter da = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.AddWithValue("@FechaDesde", fechaDesde.Date);
                cmd.Parameters.AddWithValue("@FechaHasta", fechaDesde.Date.AddDays(diasRango));
                DataTable dt = new DataTable();
                da.Fill(dt);
                return dt;
            }
        }

        public static bool GuardarEventoAdministrativo(string tipoEvento, DateTime fecha, string motivo, int registradoPorId)
        {
            const string query = @"
                INSERT INTO Administrativo_Eventos (TipoEvento, Fecha, Motivo, RegistradoPorId, FechaRegistro)
                VALUES (@TipoEvento, @Fecha, @Motivo, @RegistradoPorId, GETDATE())";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    using (SqlCommand cmd = new SqlCommand(query, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@TipoEvento", tipoEvento);
                        cmd.Parameters.AddWithValue("@Fecha", fecha.Date);
                        AddNullableParameter(cmd, "@Motivo", motivo);
                        cmd.Parameters.AddWithValue("@RegistradoPorId", registradoPorId);
                        cmd.ExecuteNonQuery();
                    }

                    RegistrarAuditoria(registradoPorId, "REGISTRO_EVENTO_ADMIN", "Se registró el evento administrativo '" + tipoEvento + "' para " + fecha.ToString("yyyy-MM-dd") + ".", registradoPorId, conn, trans);
                    trans.Commit();
                    return true;
                }
            }
        }

        public static bool MarcarEventoAusenciaComoCompletado(int idEvento, int completadoPorId)
        {
            const string querySelect = "SELECT TipoEvento, Fecha, Motivo FROM Administrativo_Eventos WHERE IdEvento = @IdEvento";
            const string queryUpdate = "UPDATE Administrativo_Eventos SET Motivo = REPLACE(Motivo, '[Ausencia:', '[RecuperacionCompletada:') WHERE IdEvento = @IdEvento";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    string tipoEvento = string.Empty;
                    DateTime? fecha = null;
                    string motivoViejo = string.Empty;

                    using (SqlCommand cmd = new SqlCommand(querySelect, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@IdEvento", idEvento);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                tipoEvento = Convert.ToString(reader["TipoEvento"]);
                                fecha = reader["Fecha"] != DBNull.Value ? (DateTime?)Convert.ToDateTime(reader["Fecha"]) : null;
                                motivoViejo = Convert.ToString(reader["Motivo"]);
                            }
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand(queryUpdate, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@IdEvento", idEvento);
                        int rows = cmd.ExecuteNonQuery();
                        
                        if (rows > 0)
                        {
                            string detalle = $"COMPLETAR_EVENTO_AUSENCIA - Evento ID: {idEvento}. Tipo: {tipoEvento}. Fecha: {fecha:dd/MM/yyyy}. Motivo anterior: {motivoViejo}";
                            RegistrarAuditoria(0, "COMPLETAR_EVENTO", detalle, completadoPorId, conn, trans);
                            trans.Commit();
                            return true;
                        }
                    }
                    trans.Rollback();
                    return false;
                }
            }
        }

        public static bool EliminarEventoAdministrativo(int idEvento, int registradoPorId)
        {
            const string querySelect = "SELECT TipoEvento, Fecha FROM Administrativo_Eventos WHERE IdEvento = @IdEvento";
            const string queryDelete = "DELETE FROM Administrativo_Eventos WHERE IdEvento = @IdEvento";

            using (SqlConnection conn = new SqlConnection(GetConnectionString()))
            {
                conn.Open();
                using (SqlTransaction trans = conn.BeginTransaction())
                {
                    string tipoEvento = string.Empty;
                    DateTime? fecha = null;

                    using (SqlCommand cmd = new SqlCommand(querySelect, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@IdEvento", idEvento);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                tipoEvento = Convert.ToString(reader["TipoEvento"]);
                                if (reader["Fecha"] != DBNull.Value)
                                    fecha = Convert.ToDateTime(reader["Fecha"]);
                            }
                        }
                    }

                    using (SqlCommand cmd = new SqlCommand(queryDelete, conn, trans))
                    {
                        cmd.Parameters.AddWithValue("@IdEvento", idEvento);
                        cmd.ExecuteNonQuery();
                    }

                    if (!string.IsNullOrWhiteSpace(tipoEvento) && fecha.HasValue)
                    {
                        RegistrarAuditoria(registradoPorId, "ELIMINAR_EVENTO_ADMIN", "Se eliminó el evento administrativo '" + tipoEvento + "' del " + fecha.Value.ToString("yyyy-MM-dd") + ".", registradoPorId, conn, trans);
                    }

                    trans.Commit();
                    return true;
                }
            }
        }
    }
}
