using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web;

namespace AspxMvc.Clases
{
    public static class MiEspacio_DataAccess
    {
        private const string CacheEventos = "MiEspacio:Eventos";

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

        private static DataTable ConsultarConCache(string clave, string query, int minutos)
        {
            DataTable almacenada = HttpRuntime.Cache[clave] as DataTable;
            if (almacenada != null)
                return almacenada.Copy();

            DataTable resultado = Consultar(query);
            HttpRuntime.Cache.Insert(
                clave,
                resultado.Copy(),
                null,
                DateTime.UtcNow.AddMinutes(minutos),
                System.Web.Caching.Cache.NoSlidingExpiration);
            return resultado;
        }

        public static DataTable ObtenerFichaPersonal(int usuarioId)
        {
            const string query = @"
                DECLARE @FotoRuta NVARCHAR(700) = NULL;
                DECLARE @FotoFecha DATETIME = NULL;

                IF OBJECT_ID('dbo.MiEspacio_FotoPerfil', 'U') IS NOT NULL
                BEGIN
                    SELECT @FotoRuta = RutaInterna,
                           @FotoFecha = FechaActualizacion
                    FROM MiEspacio_FotoPerfil
                    WHERE UsuarioId = @UsuarioId;
                END;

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
                    F.Curso4, F.Curso4Anio,
                    @FotoRuta AS RutaInterna,
                    @FotoFecha AS FotoFechaActualizacion
                FROM Usuario U
                LEFT JOIN USUARIOTIPO T ON T.idTipoUsuario = U.tipoUsuario
                LEFT JOIN Administrativo_FichaPersonal F ON F.UsuarioId = U.usu_secuencial
                WHERE U.usu_secuencial = @UsuarioId";

            return Consultar(
                query,
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = usuarioId });
        }

        public static DataTable ObtenerFotoPerfil(int usuarioId)
        {
            const string query = @"
                IF OBJECT_ID('dbo.MiEspacio_FotoPerfil', 'U') IS NOT NULL
                BEGIN
                    SELECT RutaInterna, FechaActualizacion
                    FROM MiEspacio_FotoPerfil
                    WHERE UsuarioId = @UsuarioId;
                END";

            return Consultar(
                query,
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = usuarioId });
        }

        public static string GuardarFotoPerfil(int usuarioId, string rutaInterna)
        {
            const string asegurarTabla = @"
                IF OBJECT_ID('dbo.MiEspacio_FotoPerfil', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.MiEspacio_FotoPerfil
                    (
                        UsuarioId INT NOT NULL PRIMARY KEY,
                        RutaInterna NVARCHAR(700) NOT NULL,
                        FechaActualizacion DATETIME NOT NULL DEFAULT (GETDATE())
                    );
                END";
            const string obtenerAnterior = @"
                SELECT RutaInterna
                FROM MiEspacio_FotoPerfil WITH (UPDLOCK, HOLDLOCK)
                WHERE UsuarioId = @UsuarioId";
            const string insertar = @"
                INSERT INTO MiEspacio_FotoPerfil (UsuarioId, RutaInterna, FechaActualizacion)
                VALUES (@UsuarioId, @RutaInterna, GETDATE())";
            const string actualizar = @"
                UPDATE MiEspacio_FotoPerfil
                SET RutaInterna = @RutaInterna,
                    FechaActualizacion = GETDATE()
                WHERE UsuarioId = @UsuarioId";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    using (SqlCommand comando = new SqlCommand(asegurarTabla, conexion, transaccion))
                        comando.ExecuteNonQuery();

                    string rutaAnterior;
                    using (SqlCommand comando = new SqlCommand(obtenerAnterior, conexion, transaccion))
                    {
                        comando.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = usuarioId;
                        rutaAnterior = Convert.ToString(comando.ExecuteScalar());
                    }

                    using (SqlCommand comando = new SqlCommand(
                        string.IsNullOrWhiteSpace(rutaAnterior) ? insertar : actualizar,
                        conexion,
                        transaccion))
                    {
                        comando.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = usuarioId;
                        comando.Parameters.Add("@RutaInterna", SqlDbType.NVarChar, 700).Value = rutaInterna;
                        comando.ExecuteNonQuery();
                    }

                    transaccion.Commit();
                    return rutaAnterior;
                }
            }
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
                    ISNULL(Origen, '') AS Origen,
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
                        ISNULL(C.ArchivoNombreOriginal, '') AS ArchivoNombreOriginal,
                        ISNULL(C.ArchivoTamanoBytes, 0) AS ArchivoTamanoBytes,
                        COALESCE(FechaEvento, FechaPublicacion, FechaRegistro) AS Fecha,
                        FechaLimite,
                        ISNULL(TipoSeguimiento, 'NINGUNO') AS TipoSeguimiento,
                        ISNULL(Obligatorio, 0) AS Obligatorio,
                        ISNULL(P.Estado, 'PENDIENTE') AS EstadoProgreso,
                        P.FechaCumplimiento
                    FROM MiEspacio_Contenido C
                    LEFT JOIN MiEspacio_Progreso P
                        ON P.ContenidoId = C.IdContenido
                       AND P.UsuarioId = @UsuarioId
                    WHERE C.Activo = 1
                      AND (C.FechaPublicacion IS NULL OR C.FechaPublicacion <= GETDATE())
                      AND
                      (
                          C.UsuarioId = @UsuarioId
                          OR
                          (
                              C.UsuarioId IS NULL
                              AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = @TipoUsuarioId)
                              AND (C.Area IS NULL OR LTRIM(RTRIM(C.Area)) = '' OR C.Area = @Area)
                          )
                      )
                    ORDER BY
                        CASE C.TipoContenido
                            WHEN 'COMUNICADO' THEN 1
                            WHEN 'EVENTO' THEN 2
                            WHEN 'DOCUMENTO' THEN 3
                            ELSE 4
                        END,
                        COALESCE(C.FechaEvento, C.FechaPublicacion, C.FechaRegistro) DESC,
                        C.IdContenido DESC
                END";

            return Consultar(
                query,
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = usuarioId },
                new SqlParameter("@TipoUsuarioId", SqlDbType.Int) { Value = (object)tipoUsuarioId ?? DBNull.Value },
                new SqlParameter("@Area", SqlDbType.NVarChar, 120) { Value = (object)area ?? DBNull.Value });
        }

        public static int ContarPendientes(int usuarioId)
        {
            const string query = @"
                IF OBJECT_ID('dbo.MiEspacio_Contenido', 'U') IS NULL
                   OR OBJECT_ID('dbo.MiEspacio_Progreso', 'U') IS NULL
                BEGIN
                    SELECT 0;
                    RETURN;
                END;

                SELECT COUNT(1)
                FROM MiEspacio_Contenido C
                LEFT JOIN Usuario U ON U.usu_secuencial = @UsuarioId
                LEFT JOIN Administrativo_FichaPersonal F ON F.UsuarioId = U.usu_secuencial
                LEFT JOIN MiEspacio_Progreso P
                    ON P.ContenidoId = C.IdContenido
                   AND P.UsuarioId = @UsuarioId
                WHERE C.Activo = 1
                  AND (C.FechaPublicacion IS NULL OR C.FechaPublicacion <= GETDATE())
                  AND ISNULL(C.TipoSeguimiento, 'NINGUNO') <> 'NINGUNO'
                  AND ISNULL(P.Estado, 'PENDIENTE') <> 'COMPLETADO'
                  AND
                  (
                      C.UsuarioId = @UsuarioId
                      OR
                      (
                          C.UsuarioId IS NULL
                          AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = U.tipoUsuario)
                          AND
                          (
                              NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                              OR LTRIM(RTRIM(C.Area)) = LTRIM(RTRIM(ISNULL(F.Area, '')))
                          )
                      )
                  );";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            using (SqlCommand comando = new SqlCommand(query, conexion))
            {
                comando.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = usuarioId;
                conexion.Open();
                return Convert.ToInt32(comando.ExecuteScalar());
            }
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

            return ConsultarConCache(CacheEventos, query, 1);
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
                    Observacion, Estado, MinutosSolicitados, Origen, FechaRegistro
                )
                VALUES
                (
                    @UsuarioId, @TipoNovedad, @SubTipo, @FechaInicio, @FechaFin,
                    @Observacion, 'PENDIENTE', @MinutosSolicitados, 'MI_ESPACIO', GETDATE()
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

        public static void RegistrarSolicitudVacacion(
            int usuarioId,
            DateTime fechaInicio,
            DateTime fechaRetorno,
            decimal diasSolicitados,
            decimal horasSolicitadas,
            string observacion,
            DateTime? periodoInicio,
            DateTime? periodoFin,
            decimal diasDisponiblesPeriodo,
            decimal diasTomadosPeriodo,
            decimal saldoAcumulado)
        {
            const string query = @"
                INSERT INTO Administrativo_Vacaciones
                (
                    UsuarioId, Fecha, FechaInicio, FechaRetorno, DiasSolicitados, HorasSolicitadas,
                    Observacion, EstadoSolicitud, EsPorHoras, AutorizadoSinSaldo, PeriodoInicio,
                    PeriodoFin, DiasDisponiblesPeriodo, DiasTomadosPeriodo, SaldoAcumulado,
                    RegistradoPorId, Origen, FechaRegistro
                )
                VALUES
                (
                    @UsuarioId, @FechaInicio, @FechaInicio, @FechaRetorno, @DiasSolicitados, @HorasSolicitadas,
                    @Observacion, 'PENDIENTE', @EsPorHoras, 0, @PeriodoInicio,
                    @PeriodoFin, @DiasDisponiblesPeriodo, @DiasTomadosPeriodo, @SaldoAcumulado,
                    @UsuarioId, 'MI_ESPACIO', GETDATE()
                )";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            using (SqlCommand comando = new SqlCommand(query, conexion))
            {
                comando.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = usuarioId;
                comando.Parameters.Add("@FechaInicio", SqlDbType.Date).Value = fechaInicio.Date;
                comando.Parameters.Add("@FechaRetorno", SqlDbType.Date).Value = fechaRetorno.Date;
                comando.Parameters.Add("@DiasSolicitados", SqlDbType.Decimal).Value = diasSolicitados;
                comando.Parameters["@DiasSolicitados"].Precision = 10;
                comando.Parameters["@DiasSolicitados"].Scale = 2;
                comando.Parameters.Add("@HorasSolicitadas", SqlDbType.Decimal).Value = horasSolicitadas;
                comando.Parameters["@HorasSolicitadas"].Precision = 10;
                comando.Parameters["@HorasSolicitadas"].Scale = 2;
                comando.Parameters.Add("@EsPorHoras", SqlDbType.Bit).Value = horasSolicitadas > 0m;
                comando.Parameters.Add("@Observacion", SqlDbType.NVarChar, 600).Value =
                    string.IsNullOrWhiteSpace(observacion) ? (object)DBNull.Value : observacion.Trim();
                comando.Parameters.Add("@PeriodoInicio", SqlDbType.Date).Value = (object)periodoInicio ?? DBNull.Value;
                comando.Parameters.Add("@PeriodoFin", SqlDbType.Date).Value = (object)periodoFin ?? DBNull.Value;
                comando.Parameters.Add("@DiasDisponiblesPeriodo", SqlDbType.Decimal).Value = diasDisponiblesPeriodo;
                comando.Parameters["@DiasDisponiblesPeriodo"].Precision = 10;
                comando.Parameters["@DiasDisponiblesPeriodo"].Scale = 2;
                comando.Parameters.Add("@DiasTomadosPeriodo", SqlDbType.Decimal).Value = diasTomadosPeriodo;
                comando.Parameters["@DiasTomadosPeriodo"].Precision = 10;
                comando.Parameters["@DiasTomadosPeriodo"].Scale = 2;
                comando.Parameters.Add("@SaldoAcumulado", SqlDbType.Decimal).Value = saldoAcumulado;
                comando.Parameters["@SaldoAcumulado"].Precision = 10;
                comando.Parameters["@SaldoAcumulado"].Scale = 2;

                conexion.Open();
                comando.ExecuteNonQuery();
            }
        }

        public static DataTable RegistrarApertura(int contenidoId, int usuarioId)
        {
            const string query = @"
                DECLARE @Seguimiento NVARCHAR(30);

                SELECT @Seguimiento = C.TipoSeguimiento
                FROM MiEspacio_Contenido C
                LEFT JOIN Usuario U ON U.usu_secuencial = @UsuarioId
                LEFT JOIN Administrativo_FichaPersonal F ON F.UsuarioId = U.usu_secuencial
                WHERE C.IdContenido = @ContenidoId
                  AND C.Activo = 1
                  AND (C.FechaPublicacion IS NULL OR C.FechaPublicacion <= GETDATE())
                  AND
                  (
                      C.UsuarioId = @UsuarioId
                      OR
                      (
                          C.UsuarioId IS NULL
                          AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = U.tipoUsuario)
                          AND
                          (
                              NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                              OR LTRIM(RTRIM(C.Area)) = LTRIM(RTRIM(ISNULL(F.Area, '')))
                          )
                      )
                  );

                IF @Seguimiento IS NOT NULL AND @Seguimiento <> 'NINGUNO'
                BEGIN
                    MERGE MiEspacio_Progreso AS destino
                    USING (SELECT @ContenidoId AS ContenidoId, @UsuarioId AS UsuarioId) AS origen
                    ON destino.ContenidoId = origen.ContenidoId AND destino.UsuarioId = origen.UsuarioId
                    WHEN MATCHED THEN
                        UPDATE SET
                            FechaPrimeraApertura = ISNULL(destino.FechaPrimeraApertura, GETDATE()),
                            FechaUltimaApertura = GETDATE(),
                            Estado = CASE
                                WHEN destino.Estado IN ('COMPLETADO', 'PENDIENTE_REVISION') THEN destino.Estado
                                WHEN @Seguimiento = 'APERTURA' THEN 'COMPLETADO'
                                ELSE 'EN_PROGRESO'
                            END,
                            FechaCumplimiento = CASE
                                WHEN destino.Estado IN ('COMPLETADO', 'PENDIENTE_REVISION') THEN destino.FechaCumplimiento
                                WHEN @Seguimiento = 'APERTURA' THEN GETDATE()
                                ELSE destino.FechaCumplimiento
                            END,
                            FechaActualizacion = GETDATE()
                    WHEN NOT MATCHED THEN
                        INSERT
                        (
                            ContenidoId, UsuarioId, Estado, FechaPrimeraApertura,
                            FechaUltimaApertura, FechaCumplimiento, FechaActualizacion
                        )
                        VALUES
                        (
                            @ContenidoId, @UsuarioId,
                            CASE WHEN @Seguimiento = 'APERTURA' THEN 'COMPLETADO' ELSE 'EN_PROGRESO' END,
                            GETDATE(), GETDATE(),
                            CASE WHEN @Seguimiento = 'APERTURA' THEN GETDATE() ELSE NULL END,
                            GETDATE()
                        );
                END;

                SELECT
                    C.IdContenido,
                    ISNULL(C.Url, '') AS Url,
                    ISNULL(C.ArchivoNombreOriginal, '') AS ArchivoNombreOriginal,
                    ISNULL(C.ArchivoRutaInterna, '') AS ArchivoRutaInterna,
                    ISNULL(C.ArchivoMime, '') AS ArchivoMime,
                    ISNULL(C.ArchivoTamanoBytes, 0) AS ArchivoTamanoBytes,
                    ISNULL(C.TipoSeguimiento, 'NINGUNO') AS TipoSeguimiento
                FROM MiEspacio_Contenido C
                LEFT JOIN Usuario U ON U.usu_secuencial = @UsuarioId
                LEFT JOIN Administrativo_FichaPersonal F ON F.UsuarioId = U.usu_secuencial
                WHERE C.IdContenido = @ContenidoId
                  AND C.Activo = 1
                  AND (C.FechaPublicacion IS NULL OR C.FechaPublicacion <= GETDATE())
                  AND
                  (
                      C.UsuarioId = @UsuarioId
                      OR
                      (
                          C.UsuarioId IS NULL
                          AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = U.tipoUsuario)
                          AND
                          (
                              NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                              OR LTRIM(RTRIM(C.Area)) = LTRIM(RTRIM(ISNULL(F.Area, '')))
                          )
                      )
                  );";

            return Consultar(
                query,
                new SqlParameter("@ContenidoId", SqlDbType.Int) { Value = contenidoId },
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = usuarioId });
        }

        public static DataTable ObtenerContenidoParaAbrir(int contenidoId, int usuarioId)
        {
            const string query = @"
                SELECT
                    C.IdContenido,
                    ISNULL(C.Url, '') AS Url,
                    ISNULL(C.ArchivoNombreOriginal, '') AS ArchivoNombreOriginal,
                    ISNULL(C.ArchivoRutaInterna, '') AS ArchivoRutaInterna,
                    ISNULL(C.ArchivoMime, '') AS ArchivoMime,
                    ISNULL(C.ArchivoTamanoBytes, 0) AS ArchivoTamanoBytes,
                    ISNULL(C.TipoSeguimiento, 'NINGUNO') AS TipoSeguimiento
                FROM MiEspacio_Contenido C
                LEFT JOIN Usuario U ON U.usu_secuencial = @UsuarioId
                LEFT JOIN Administrativo_FichaPersonal F ON F.UsuarioId = U.usu_secuencial
                WHERE C.IdContenido = @ContenidoId
                  AND C.Activo = 1
                  AND (C.FechaPublicacion IS NULL OR C.FechaPublicacion <= GETDATE())
                  AND
                  (
                      C.UsuarioId = @UsuarioId
                      OR
                      (
                          C.UsuarioId IS NULL
                          AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = U.tipoUsuario)
                          AND
                          (
                              NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                              OR LTRIM(RTRIM(C.Area)) = LTRIM(RTRIM(ISNULL(F.Area, '')))
                          )
                      )
                  );";

            return Consultar(
                query,
                new SqlParameter("@ContenidoId", SqlDbType.Int) { Value = contenidoId },
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = usuarioId });
        }

        public static string RegistrarCumplimiento(
            int contenidoId,
            int usuarioId,
            string comentarioColaborador)
        {
            const string query = @"
                DECLARE @Seguimiento NVARCHAR(30);

                SELECT @Seguimiento = C.TipoSeguimiento
                FROM MiEspacio_Contenido C
                LEFT JOIN Usuario U ON U.usu_secuencial = @UsuarioId
                LEFT JOIN Administrativo_FichaPersonal F ON F.UsuarioId = U.usu_secuencial
                WHERE C.IdContenido = @ContenidoId
                  AND C.Activo = 1
                  AND (C.FechaPublicacion IS NULL OR C.FechaPublicacion <= GETDATE())
                  AND C.TipoSeguimiento IN ('CONFIRMACION', 'REVISION')
                  AND
                  (
                      C.UsuarioId = @UsuarioId
                      OR
                      (
                          C.UsuarioId IS NULL
                          AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = U.tipoUsuario)
                          AND
                          (
                              NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                              OR LTRIM(RTRIM(C.Area)) = LTRIM(RTRIM(ISNULL(F.Area, '')))
                          )
                      )
                  );

                IF @Seguimiento IS NULL
                    RAISERROR('El contenido no requiere confirmación o no está asignado al usuario.', 16, 1);

                DECLARE @Estado NVARCHAR(30) =
                    CASE WHEN @Seguimiento = 'REVISION' THEN 'PENDIENTE_REVISION' ELSE 'COMPLETADO' END;

                MERGE MiEspacio_Progreso AS destino
                USING (SELECT @ContenidoId AS ContenidoId, @UsuarioId AS UsuarioId) AS origen
                ON destino.ContenidoId = origen.ContenidoId AND destino.UsuarioId = origen.UsuarioId
                WHEN MATCHED THEN
                    UPDATE SET
                        Estado = @Estado,
                        ComentarioColaborador = @ComentarioColaborador,
                        FechaCumplimiento = GETDATE(),
                        FechaActualizacion = GETDATE()
                WHEN NOT MATCHED THEN
                    INSERT
                    (
                        ContenidoId, UsuarioId, Estado, FechaPrimeraApertura,
                        FechaUltimaApertura, FechaCumplimiento, ComentarioColaborador, FechaActualizacion
                    )
                    VALUES
                    (
                        @ContenidoId, @UsuarioId, @Estado, GETDATE(),
                        GETDATE(), GETDATE(), @ComentarioColaborador, GETDATE()
                    );

                SELECT @Estado;";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            using (SqlCommand comando = new SqlCommand(query, conexion))
            {
                comando.Parameters.Add("@ContenidoId", SqlDbType.Int).Value = contenidoId;
                comando.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = usuarioId;
                comando.Parameters.Add("@ComentarioColaborador", SqlDbType.NVarChar, 600).Value =
                    string.IsNullOrWhiteSpace(comentarioColaborador)
                        ? (object)DBNull.Value
                        : comentarioColaborador.Trim();
                conexion.Open();
                return Convert.ToString(comando.ExecuteScalar());
            }
        }

        public static bool ArchivarSiTodosCompletaron(int contenidoId, int usuarioActorId)
        {
            const string query = @"
                DECLARE @Archivados TABLE (IdContenido INT);

                UPDATE C
                SET Activo = 0,
                    ModificadoPorId = @UsuarioActorId,
                    FechaModificacion = GETDATE()
                OUTPUT INSERTED.IdContenido INTO @Archivados (IdContenido)
                FROM MiEspacio_Contenido C
                WHERE C.IdContenido = @ContenidoId
                  AND C.Activo = 1
                  AND ISNULL(C.TipoSeguimiento, 'NINGUNO') <> 'NINGUNO'
                  AND EXISTS
                  (
                      SELECT 1
                      FROM Usuario U
                      LEFT JOIN Administrativo_FichaPersonal F
                          ON F.UsuarioId = U.usu_secuencial
                      WHERE
                          C.UsuarioId = U.usu_secuencial
                          OR
                          (
                              C.UsuarioId IS NULL
                              AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = U.tipoUsuario)
                              AND
                              (
                                  NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                                  OR LTRIM(RTRIM(C.Area)) = LTRIM(RTRIM(ISNULL(F.Area, '')))
                              )
                          )
                  )
                  AND NOT EXISTS
                  (
                      SELECT 1
                      FROM Usuario U
                      LEFT JOIN Administrativo_FichaPersonal F
                          ON F.UsuarioId = U.usu_secuencial
                      LEFT JOIN MiEspacio_Progreso P
                          ON P.ContenidoId = C.IdContenido
                         AND P.UsuarioId = U.usu_secuencial
                      WHERE
                      (
                          C.UsuarioId = U.usu_secuencial
                          OR
                          (
                              C.UsuarioId IS NULL
                              AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = U.tipoUsuario)
                              AND
                              (
                                  NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                                  OR LTRIM(RTRIM(C.Area)) = LTRIM(RTRIM(ISNULL(F.Area, '')))
                              )
                          )
                      )
                      AND ISNULL(P.Estado, 'PENDIENTE') <> 'COMPLETADO'
                  );

                IF EXISTS (SELECT 1 FROM @Archivados)
                   AND OBJECT_ID('dbo.MiEspacio_Auditoria', 'U') IS NOT NULL
                BEGIN
                    INSERT INTO MiEspacio_Auditoria
                        (Accion, Entidad, EntidadId, UsuarioActorId, Detalle, FechaRegistro)
                    VALUES
                        ('ARCHIVAR_AUTOMATICO', 'CONTENIDO', @ContenidoId, @UsuarioActorId,
                         'Todos los colaboradores asignados completaron la acción.', GETDATE());
                END;

                SELECT COUNT(1) FROM @Archivados;";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            using (SqlCommand comando = new SqlCommand(query, conexion))
            {
                comando.Parameters.Add("@ContenidoId", SqlDbType.Int).Value = contenidoId;
                comando.Parameters.Add("@UsuarioActorId", SqlDbType.Int).Value = usuarioActorId;
                conexion.Open();
                return Convert.ToInt32(comando.ExecuteScalar()) > 0;
            }
        }
    }
}
