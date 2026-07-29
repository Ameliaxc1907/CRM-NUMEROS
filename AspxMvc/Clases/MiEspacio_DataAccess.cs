using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace AspxMvc.Clases
{
    public static class MiEspacio_DataAccess
    {
        private static string GetConnectionString()
        {
            const string principal = "TFacturacionConnectionString1";
            if (ConfigurationManager.ConnectionStrings[principal] != null)
                return ConfigurationManager.ConnectionStrings[principal].ConnectionString;

            if (ConfigurationManager.ConnectionStrings["DefaultConnection"] != null)
                return ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString;

            throw new InvalidOperationException("No se encontró la cadena de conexión para Mi Espacio.");
        }

        private static DataTable Consultar(string query, params SqlParameter[] parametros)
        {
            DataTable resultado = new DataTable();
            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            using (SqlCommand comando = new SqlCommand(query, conexion))
            using (SqlDataAdapter adaptador = new SqlDataAdapter(comando))
            {
                if (parametros != null && parametros.Length > 0)
                    comando.Parameters.AddRange(parametros);

                adaptador.Fill(resultado);
            }

            return resultado;
        }

        public static DataTable ObtenerFichaPersonal(int usuarioId)
        {
            const string query = @"
                SELECT
                    U.usu_secuencial AS UsuarioId,
                    U.tipoUsuario AS TipoUsuarioId,
                    ISNULL(NULLIF(LTRIM(RTRIM(ISNULL(U.Apellidos, '') + ' ' + ISNULL(U.Nombres, ''))), ''), U.usu_nombre) AS NombreCompleto,
                    U.usu_userName AS NombreUsuario,
                    ISNULL(T.descripcion, 'Colaborador') AS Perfil,
                    F.Area,
                    F.Cargo,
                    F.JefeInmediato,
                    F.CorreoCorporativo,
                    COALESCE(NULLIF(F.CorreoPersonal, ''), NULLIF(U.usu_email, ''), U.email) AS CorreoPersonal,
                    F.Telefono,
                    F.Celular,
                    F.TipoContrato,
                    F.EstadoPersonal,
                    F.FechaIngreso,
                    F.Curso1, F.Curso1Anio,
                    F.Curso2, F.Curso2Anio,
                    F.Curso3, F.Curso3Anio,
                    F.Curso4, F.Curso4Anio
                FROM Usuario U
                LEFT JOIN USUARIOTIPO T ON T.idTipoUsuario = U.tipoUsuario
                LEFT JOIN Administrativo_FichaPersonal F ON F.UsuarioId = U.usu_secuencial
                WHERE U.usu_secuencial = @UsuarioId";

            return Consultar(
                query,
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = usuarioId });
        }

        public static DataTable ObtenerVacaciones(int usuarioId)
        {
            const string query = @"
                SELECT
                    IdVacacion,
                    ISNULL(FechaInicio, Fecha) AS FechaInicio,
                    FechaRetorno,
                    ISNULL(DiasSolicitados, 0) AS DiasSolicitados,
                    ISNULL(HorasSolicitadas, 0) AS HorasSolicitadas,
                    ISNULL(EstadoSolicitud, 'APROBADA') AS EstadoSolicitud,
                    ISNULL(Observacion, '') AS Observacion
                FROM Administrativo_Vacaciones
                WHERE UsuarioId = @UsuarioId
                ORDER BY ISNULL(FechaInicio, Fecha) DESC, IdVacacion DESC";

            return Consultar(
                query,
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = usuarioId });
        }

        public static DataTable ObtenerSolicitudes(int usuarioId)
        {
            const string query = @"
                SELECT TOP 20
                    IdNovedad,
                    TipoNovedad,
                    SubTipo,
                    FechaInicio,
                    FechaFin,
                    ISNULL(Observacion, '') AS Observacion,
                    ISNULL(Estado, 'PENDIENTE') AS Estado,
                    FechaRegistro
                FROM Asistencia_Novedades
                WHERE UsuarioId = @UsuarioId
                  AND ISNULL(TipoNovedad, '') <> 'INACTIVIDAD'
                ORDER BY FechaRegistro DESC, IdNovedad DESC";

            return Consultar(
                query,
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = usuarioId });
        }

        public static DataTable ObtenerContenido(int usuarioId, int? tipoUsuarioId, string area)
        {
            const string query = @"
                IF OBJECT_ID('dbo.MiEspacio_Contenido', 'U') IS NOT NULL
                BEGIN
                    SELECT
                        IdContenido,
                        TipoContenido,
                        Categoria,
                        Titulo,
                        Descripcion,
                        Url,
                        COALESCE(FechaEvento, FechaPublicacion, FechaRegistro) AS Fecha
                    FROM MiEspacio_Contenido
                    WHERE Activo = 1
                      AND (FechaPublicacion IS NULL OR FechaPublicacion <= GETDATE())
                      AND
                      (
                          UsuarioId = @UsuarioId
                          OR
                          (
                              UsuarioId IS NULL
                              AND (TipoUsuarioId IS NULL OR TipoUsuarioId = @TipoUsuarioId)
                              AND (Area IS NULL OR LTRIM(RTRIM(Area)) = '' OR Area = @Area)
                          )
                      )
                    ORDER BY
                        CASE TipoContenido
                            WHEN 'COMUNICADO' THEN 1
                            WHEN 'EVENTO' THEN 2
                            WHEN 'DOCUMENTO' THEN 3
                            ELSE 4
                        END,
                        COALESCE(FechaEvento, FechaPublicacion, FechaRegistro) DESC,
                        IdContenido DESC
                END";

            return Consultar(
                query,
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = usuarioId },
                new SqlParameter("@TipoUsuarioId", SqlDbType.Int) { Value = (object)tipoUsuarioId ?? DBNull.Value },
                new SqlParameter("@Area", SqlDbType.NVarChar, 120) { Value = (object)area ?? DBNull.Value });
        }

        public static DataTable ObtenerEventos()
        {
            const string query = @"
                IF OBJECT_ID('dbo.Administrativo_Eventos', 'U') IS NOT NULL
                BEGIN
                    SELECT TOP 12
                        IdEvento,
                        TipoEvento,
                        Fecha,
                        Motivo
                    FROM Administrativo_Eventos
                    WHERE Fecha >= CAST(GETDATE() AS DATE)
                    ORDER BY Fecha, IdEvento
                END";

            return Consultar(query);
        }

        public static void RegistrarSolicitud(
            int usuarioId,
            string tipo,
            string subtipo,
            DateTime fechaInicio,
            DateTime fechaFin,
            string detalle,
            int minutosSolicitados)
        {
            const string query = @"
                INSERT INTO Asistencia_Novedades
                (
                    UsuarioId, TipoNovedad, SubTipo, FechaInicio, FechaFin,
                    Observacion, Estado, MinutosSolicitados, FechaRegistro
                )
                VALUES
                (
                    @UsuarioId, @TipoNovedad, @SubTipo, @FechaInicio, @FechaFin,
                    @Observacion, 'PENDIENTE', @MinutosSolicitados, GETDATE()
                )";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            using (SqlCommand comando = new SqlCommand(query, conexion))
            {
                comando.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = usuarioId;
                comando.Parameters.Add("@TipoNovedad", SqlDbType.NVarChar, 80).Value = tipo;
                comando.Parameters.Add("@SubTipo", SqlDbType.NVarChar, 120).Value = subtipo;
                comando.Parameters.Add("@FechaInicio", SqlDbType.DateTime).Value = fechaInicio;
                comando.Parameters.Add("@FechaFin", SqlDbType.DateTime).Value = fechaFin;
                comando.Parameters.Add("@Observacion", SqlDbType.NVarChar, 600).Value =
                    string.IsNullOrWhiteSpace(detalle) ? (object)DBNull.Value : detalle.Trim();
                comando.Parameters.Add("@MinutosSolicitados", SqlDbType.Int).Value = Math.Max(0, minutosSolicitados);

                conexion.Open();
                comando.ExecuteNonQuery();
            }
        }
    }
}
