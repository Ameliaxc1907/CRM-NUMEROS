using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Web;

namespace AspxMvc.Clases
{
    public static class ConfigurarEspacio_DataAccess
    {
        private const string CacheEstructura = "ConfigurarEspacio:EstructuraDisponible";
        private const string CacheColaboradores = "ConfigurarEspacio:Colaboradores";
        private const string CachePerfiles = "ConfigurarEspacio:Perfiles";
        private const string CacheAreas = "ConfigurarEspacio:Areas";

        private static string GetConnectionString()
        {
            const string principal = "TFacturacionConnectionString1";
            if (ConfigurationManager.ConnectionStrings[principal] != null)
                return ConfigurationManager.ConnectionStrings[principal].ConnectionString;

            if (ConfigurationManager.ConnectionStrings["DefaultConnection"] != null)
                return ConfigurationManager.ConnectionStrings["DefaultConnection"].ConnectionString;

            throw new InvalidOperationException("No se encontró la cadena de conexión para Configurar Espacio.");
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

        public static bool EstructuraDisponible()
        {
            object almacenado = HttpRuntime.Cache[CacheEstructura];
            if (almacenado is bool)
                return (bool)almacenado;

            const string query = @"
                SELECT CASE
                    WHEN OBJECT_ID('dbo.MiEspacio_Contenido', 'U') IS NOT NULL
                     AND OBJECT_ID('dbo.MiEspacio_Progreso', 'U') IS NOT NULL
                     AND OBJECT_ID('dbo.MiEspacio_Auditoria', 'U') IS NOT NULL
                     AND COL_LENGTH('dbo.Asistencia_Novedades', 'Origen') IS NOT NULL
                     AND COL_LENGTH('dbo.Administrativo_Vacaciones', 'Origen') IS NOT NULL
                     AND COL_LENGTH('dbo.MiEspacio_Contenido', 'ArchivoRutaInterna') IS NOT NULL
                    THEN 1 ELSE 0 END";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            using (SqlCommand comando = new SqlCommand(query, conexion))
            {
                conexion.Open();
                bool disponible = Convert.ToInt32(comando.ExecuteScalar()) == 1;
                HttpRuntime.Cache.Insert(
                    CacheEstructura,
                    disponible,
                    null,
                    DateTime.UtcNow.AddMinutes(5),
                    System.Web.Caching.Cache.NoSlidingExpiration);
                return disponible;
            }
        }

        public static DataTable ObtenerColaboradores()
        {
            const string query = @"
                SELECT
                    U.usu_secuencial AS Id,
                    ISNULL(
                        NULLIF(LTRIM(RTRIM(ISNULL(U.Apellidos, '') + ' ' + ISNULL(U.Nombres, ''))), ''),
                        ISNULL(NULLIF(U.usu_nombre, ''), U.usu_userName)
                    ) AS Nombre,
                    ISNULL(NULLIF(F.Area, ''), ISNULL(T.descripcion, 'Sin área')) AS Detalle
                FROM Usuario U
                LEFT JOIN USUARIOTIPO T ON T.idTipoUsuario = U.tipoUsuario
                LEFT JOIN Administrativo_FichaPersonal F ON F.UsuarioId = U.usu_secuencial
                ORDER BY Nombre";

            return ConsultarConCache(CacheColaboradores, query, 1);
        }

        public static bool ColaboradorExiste(int usuarioId)
        {
            const string query = @"
                SELECT COUNT(1)
                FROM Usuario
                WHERE usu_secuencial = @UsuarioId";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            using (SqlCommand comando = new SqlCommand(query, conexion))
            {
                comando.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = usuarioId;
                conexion.Open();
                return Convert.ToInt32(comando.ExecuteScalar()) > 0;
            }
        }

        public static DataTable ObtenerPerfiles()
        {
            const string query = @"
                SELECT idTipoUsuario AS Id, descripcion AS Nombre
                FROM USUARIOTIPO
                WHERE NULLIF(LTRIM(RTRIM(descripcion)), '') IS NOT NULL
                ORDER BY descripcion";

            return ConsultarConCache(CachePerfiles, query, 2);
        }

        public static DataTable ObtenerAreas()
        {
            const string query = @"
                SELECT DISTINCT LTRIM(RTRIM(Area)) AS Area
                FROM Administrativo_FichaPersonal
                WHERE NULLIF(LTRIM(RTRIM(Area)), '') IS NOT NULL
                ORDER BY Area";

            return ConsultarConCache(CacheAreas, query, 2);
        }

        public static DataTable ObtenerTotales(string tipo, int? usuarioId)
        {
            const string query = @"
                ;WITH ContenidosFiltrados AS
                (
                    SELECT C.IdContenido, ISNULL(C.Activo, 0) AS Activo
                    FROM MiEspacio_Contenido C
                    WHERE (@Tipo = '' OR C.TipoContenido = @Tipo)
                      AND
                      (
                          @UsuarioId IS NULL
                          OR C.UsuarioId = @UsuarioId
                          OR EXISTS
                          (
                              SELECT 1
                              FROM Usuario UF
                              LEFT JOIN Administrativo_FichaPersonal FF ON FF.UsuarioId = UF.usu_secuencial
                              WHERE UF.usu_secuencial = @UsuarioId
                                AND C.UsuarioId IS NULL
                                AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = UF.tipoUsuario)
                                AND
                                (
                                    NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                                    OR LTRIM(RTRIM(C.Area)) = LTRIM(RTRIM(ISNULL(FF.Area, '')))
                                )
                          )
                      )
                )
                SELECT
                    (SELECT COUNT(1) FROM ContenidosFiltrados WHERE Activo = 1) AS ContenidosActivos,
                    (SELECT COUNT(1) FROM ContenidosFiltrados WHERE Activo = 0) AS ContenidosArchivados,
                    (
                        SELECT COUNT(1)
                        FROM Administrativo_Vacaciones V
                        WHERE (@UsuarioId IS NULL OR V.UsuarioId = @UsuarioId)
                          AND ISNULL(V.EstadoSolicitud, 'APROBADA') = 'PENDIENTE'
                    ) AS VacacionesPendientes,
                    (
                        SELECT COUNT(1)
                        FROM Asistencia_Novedades N
                        WHERE N.Origen = 'MI_ESPACIO'
                          AND (@UsuarioId IS NULL OR N.UsuarioId = @UsuarioId)
                          AND ISNULL(N.Estado, 'PENDIENTE') = 'PENDIENTE'
                          AND (@Tipo = '' OR N.TipoNovedad = @Tipo)
                    ) AS SolicitudesPendientes,
                    (
                        SELECT COUNT(1)
                        FROM MiEspacio_Contenido C
                        INNER JOIN Usuario U
                            ON C.UsuarioId = U.usu_secuencial
                            OR
                            (
                                C.UsuarioId IS NULL
                                AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = U.tipoUsuario)
                                AND
                                (
                                    NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                                    OR EXISTS
                                    (
                                        SELECT 1
                                        FROM Administrativo_FichaPersonal F
                                        WHERE F.UsuarioId = U.usu_secuencial
                                          AND LTRIM(RTRIM(ISNULL(F.Area, ''))) = LTRIM(RTRIM(C.Area))
                                    )
                                )
                            )
                        LEFT JOIN MiEspacio_Progreso P
                            ON P.ContenidoId = C.IdContenido
                           AND P.UsuarioId = U.usu_secuencial
                        WHERE C.Activo = 1
                          AND C.TipoSeguimiento <> 'NINGUNO'
                          AND (@UsuarioId IS NULL OR U.usu_secuencial = @UsuarioId)
                          AND (@Tipo = '' OR C.TipoContenido = @Tipo)
                          AND ISNULL(P.Estado, 'PENDIENTE') IN ('PENDIENTE', 'EN_PROGRESO', 'PENDIENTE_REVISION')
                    ) AS CumplimientosPendientes";

            return Consultar(
                query,
                new SqlParameter("@Tipo", SqlDbType.NVarChar, 80) { Value = (tipo ?? string.Empty).Trim().ToUpperInvariant() },
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = (object)usuarioId ?? DBNull.Value });
        }

        public static DataTable ObtenerContenidos(string tipo, int? usuarioId, string estadoContenido)
        {
            const string query = @"
                SELECT TOP 250
                    C.IdContenido,
                    C.TipoContenido,
                    ISNULL(C.Categoria, '') AS Categoria,
                    C.Titulo,
                    ISNULL(C.Descripcion, '') AS Descripcion,
                    ISNULL(C.Url, '') AS Url,
                    ISNULL(C.ArchivoNombreOriginal, '') AS ArchivoNombreOriginal,
                    ISNULL(C.ArchivoTamanoBytes, 0) AS ArchivoTamanoBytes,
                    ISNULL(C.Area, '') AS Area,
                    C.TipoUsuarioId,
                    C.UsuarioId,
                    C.FechaPublicacion,
                    C.FechaEvento,
                    C.FechaLimite,
                    ISNULL(C.TipoSeguimiento, 'NINGUNO') AS TipoSeguimiento,
                    ISNULL(C.Obligatorio, 0) AS Obligatorio,
                    C.Activo,
                    CASE
                        WHEN C.UsuarioId IS NOT NULL THEN
                            'Colaborador · ' + ISNULL(
                                NULLIF(LTRIM(RTRIM(ISNULL(AU.Apellidos, '') + ' ' + ISNULL(AU.Nombres, ''))), ''),
                                ISNULL(NULLIF(AU.usu_nombre, ''), ISNULL(AU.usu_userName, 'Sin identificar'))
                            )
                        WHEN C.TipoUsuarioId IS NOT NULL THEN 'Perfil'
                        WHEN NULLIF(LTRIM(RTRIM(C.Area)), '') IS NOT NULL THEN 'Área'
                        ELSE 'Toda la empresa'
                    END AS Audiencia,
                    ISNULL(A.Asignados, 0) AS Asignados,
                    ISNULL(P.Iniciados, 0) AS Iniciados,
                    ISNULL(P.Completados, 0) AS Completados
                FROM MiEspacio_Contenido C
                OUTER APPLY
                (
                    SELECT COUNT(1) AS Asignados
                    FROM Usuario U2
                    LEFT JOIN Administrativo_FichaPersonal F2 ON F2.UsuarioId = U2.usu_secuencial
                    WHERE
                        C.UsuarioId = U2.usu_secuencial
                        OR
                        (
                            C.UsuarioId IS NULL
                            AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = U2.tipoUsuario)
                            AND
                            (
                                NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                                OR LTRIM(RTRIM(C.Area)) = LTRIM(RTRIM(ISNULL(F2.Area, '')))
                            )
                        )
                ) A
                OUTER APPLY
                (
                    SELECT
                        COUNT(1) AS Iniciados,
                        SUM(CASE WHEN MP.Estado = 'COMPLETADO' THEN 1 ELSE 0 END) AS Completados
                    FROM MiEspacio_Progreso MP
                    INNER JOIN Usuario UP ON UP.usu_secuencial = MP.UsuarioId
                    LEFT JOIN Administrativo_FichaPersonal FP ON FP.UsuarioId = UP.usu_secuencial
                    WHERE MP.ContenidoId = C.IdContenido
                      AND
                      (
                          C.UsuarioId = UP.usu_secuencial
                          OR
                          (
                              C.UsuarioId IS NULL
                              AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = UP.tipoUsuario)
                              AND
                              (
                                  NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                                  OR LTRIM(RTRIM(C.Area)) = LTRIM(RTRIM(ISNULL(FP.Area, '')))
                              )
                          )
                      )
                ) P
                LEFT JOIN Usuario AU ON AU.usu_secuencial = C.UsuarioId
                WHERE (@Tipo = '' OR C.TipoContenido = @Tipo)
                  AND
                  (
                      @EstadoContenido = 'TODOS'
                      OR (@EstadoContenido = 'ACTIVOS' AND C.Activo = 1)
                      OR (@EstadoContenido = 'ARCHIVADOS' AND C.Activo = 0)
                  )
                  AND
                  (
                      @UsuarioId IS NULL
                      OR C.UsuarioId = @UsuarioId
                      OR EXISTS
                      (
                          SELECT 1
                          FROM Usuario UF
                          LEFT JOIN Administrativo_FichaPersonal FF ON FF.UsuarioId = UF.usu_secuencial
                          WHERE UF.usu_secuencial = @UsuarioId
                            AND C.UsuarioId IS NULL
                            AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = UF.tipoUsuario)
                            AND
                            (
                                NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                                OR LTRIM(RTRIM(C.Area)) = LTRIM(RTRIM(ISNULL(FF.Area, '')))
                            )
                      )
                  )
                ORDER BY C.Activo DESC, C.FechaRegistro DESC, C.IdContenido DESC";

            return Consultar(
                query,
                new SqlParameter("@Tipo", SqlDbType.NVarChar, 30) { Value = (tipo ?? string.Empty).Trim().ToUpperInvariant() },
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = (object)usuarioId ?? DBNull.Value },
                new SqlParameter("@EstadoContenido", SqlDbType.NVarChar, 12) { Value = (estadoContenido ?? "ACTIVOS").Trim().ToUpperInvariant() });
        }

        public static int GuardarContenido(
            int? contenidoId,
            string tipo,
            string categoria,
            string titulo,
            string descripcion,
            string url,
            string archivoNombreOriginal,
            string archivoRutaInterna,
            string archivoMime,
            long? archivoTamanoBytes,
            string area,
            int? tipoUsuarioId,
            int? usuarioId,
            DateTime? fechaPublicacion,
            DateTime? fechaEvento,
            DateTime? fechaLimite,
            string tipoSeguimiento,
            bool obligatorio,
            int administradorId)
        {
            const string query = @"
                DECLARE @Id INT = @IdContenido;

                IF @UsuarioId IS NOT NULL
                   AND NOT EXISTS
                   (
                       SELECT 1
                       FROM Usuario
                       WHERE usu_secuencial = @UsuarioId
                   )
                BEGIN
                    RAISERROR('El colaborador seleccionado ya no existe.', 16, 1);
                    RETURN;
                END;

                IF @Id IS NULL OR NOT EXISTS (SELECT 1 FROM MiEspacio_Contenido WHERE IdContenido = @Id)
                BEGIN
                    INSERT INTO MiEspacio_Contenido
                    (
                        TipoContenido, Categoria, Titulo, Descripcion, Url,
                        ArchivoNombreOriginal, ArchivoRutaInterna, ArchivoMime, ArchivoTamanoBytes,
                        Area, TipoUsuarioId, UsuarioId, FechaPublicacion, FechaEvento,
                        FechaLimite, TipoSeguimiento, Obligatorio, Activo,
                        CreadoPorId, FechaRegistro, ModificadoPorId, FechaModificacion
                    )
                    VALUES
                    (
                        @TipoContenido, @Categoria, @Titulo, @Descripcion, @Url,
                        @ArchivoNombreOriginal, @ArchivoRutaInterna, @ArchivoMime, @ArchivoTamanoBytes,
                        @Area, @TipoUsuarioId, @UsuarioId, ISNULL(@FechaPublicacion, GETDATE()), @FechaEvento,
                        @FechaLimite, @TipoSeguimiento, @Obligatorio, 1,
                        @AdministradorId, GETDATE(), @AdministradorId, GETDATE()
                    );
                    SET @Id = CONVERT(INT, SCOPE_IDENTITY());
                END
                ELSE
                BEGIN
                    UPDATE MiEspacio_Contenido
                    SET TipoContenido = @TipoContenido,
                        Categoria = @Categoria,
                        Titulo = @Titulo,
                        Descripcion = @Descripcion,
                        Url = @Url,
                        ArchivoNombreOriginal = COALESCE(@ArchivoNombreOriginal, ArchivoNombreOriginal),
                        ArchivoRutaInterna = COALESCE(@ArchivoRutaInterna, ArchivoRutaInterna),
                        ArchivoMime = COALESCE(@ArchivoMime, ArchivoMime),
                        ArchivoTamanoBytes = COALESCE(@ArchivoTamanoBytes, ArchivoTamanoBytes),
                        Area = @Area,
                        TipoUsuarioId = @TipoUsuarioId,
                        UsuarioId = @UsuarioId,
                        FechaPublicacion = ISNULL(@FechaPublicacion, GETDATE()),
                        FechaEvento = @FechaEvento,
                        FechaLimite = @FechaLimite,
                        TipoSeguimiento = @TipoSeguimiento,
                        Obligatorio = @Obligatorio,
                        ModificadoPorId = @AdministradorId,
                        FechaModificacion = GETDATE()
                    WHERE IdContenido = @Id;
                END;

                IF @TipoSeguimiento <> 'NINGUNO'
                BEGIN
                    INSERT INTO MiEspacio_Progreso
                    (
                        ContenidoId,
                        UsuarioId,
                        Estado,
                        FechaActualizacion
                    )
                    SELECT DISTINCT
                        @Id,
                        U.usu_secuencial,
                        'PENDIENTE',
                        GETDATE()
                    FROM Usuario U
                    LEFT JOIN Administrativo_FichaPersonal F
                        ON F.UsuarioId = U.usu_secuencial
                    WHERE
                    (
                        @UsuarioId = U.usu_secuencial
                        OR
                        (
                            @UsuarioId IS NULL
                            AND (@TipoUsuarioId IS NULL OR @TipoUsuarioId = U.tipoUsuario)
                            AND
                            (
                                NULLIF(LTRIM(RTRIM(@Area)), '') IS NULL
                                OR LTRIM(RTRIM(@Area)) = LTRIM(RTRIM(ISNULL(F.Area, '')))
                            )
                        )
                    )
                    AND NOT EXISTS
                    (
                        SELECT 1
                        FROM MiEspacio_Progreso P
                        WHERE P.ContenidoId = @Id
                          AND P.UsuarioId = U.usu_secuencial
                    );
                END;

                SELECT @Id;";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    int id;
                    using (SqlCommand comando = new SqlCommand(query, conexion, transaccion))
                    {
                        comando.Parameters.Add("@IdContenido", SqlDbType.Int).Value = (object)contenidoId ?? DBNull.Value;
                        comando.Parameters.Add("@TipoContenido", SqlDbType.NVarChar, 30).Value = tipo;
                        AgregarTextoNullable(comando, "@Categoria", 100, categoria);
                        comando.Parameters.Add("@Titulo", SqlDbType.NVarChar, 180).Value = titulo;
                        AgregarTextoNullable(comando, "@Descripcion", 1000, descripcion);
                        AgregarTextoNullable(comando, "@Url", 700, url);
                        AgregarTextoNullable(comando, "@ArchivoNombreOriginal", 260, archivoNombreOriginal);
                        AgregarTextoNullable(comando, "@ArchivoRutaInterna", 700, archivoRutaInterna);
                        AgregarTextoNullable(comando, "@ArchivoMime", 120, archivoMime);
                        comando.Parameters.Add("@ArchivoTamanoBytes", SqlDbType.BigInt).Value =
                            (object)archivoTamanoBytes ?? DBNull.Value;
                        AgregarTextoNullable(comando, "@Area", 120, area);
                        comando.Parameters.Add("@TipoUsuarioId", SqlDbType.Int).Value = (object)tipoUsuarioId ?? DBNull.Value;
                        comando.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = (object)usuarioId ?? DBNull.Value;
                        comando.Parameters.Add("@FechaPublicacion", SqlDbType.DateTime).Value = (object)fechaPublicacion ?? DBNull.Value;
                        comando.Parameters.Add("@FechaEvento", SqlDbType.DateTime).Value = (object)fechaEvento ?? DBNull.Value;
                        comando.Parameters.Add("@FechaLimite", SqlDbType.DateTime).Value = (object)fechaLimite ?? DBNull.Value;
                        comando.Parameters.Add("@TipoSeguimiento", SqlDbType.NVarChar, 30).Value = tipoSeguimiento;
                        comando.Parameters.Add("@Obligatorio", SqlDbType.Bit).Value = obligatorio;
                        comando.Parameters.Add("@AdministradorId", SqlDbType.Int).Value = administradorId;
                        id = Convert.ToInt32(comando.ExecuteScalar());
                    }

                    RegistrarAuditoria(
                        contenidoId.HasValue ? "ACTUALIZAR_CONTENIDO" : "CREAR_CONTENIDO",
                        "CONTENIDO",
                        id,
                        administradorId,
                        "Contenido: " + titulo,
                        conexion,
                        transaccion);
                    transaccion.Commit();
                    return id;
                }
            }
        }

        public static void CambiarEstadoContenido(int contenidoId, bool activo, int administradorId)
        {
            const string query = @"
                UPDATE MiEspacio_Contenido
                SET Activo = @Activo,
                    ModificadoPorId = @AdministradorId,
                    FechaModificacion = GETDATE()
                WHERE IdContenido = @IdContenido";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    using (SqlCommand comando = new SqlCommand(query, conexion, transaccion))
                    {
                        comando.Parameters.Add("@IdContenido", SqlDbType.Int).Value = contenidoId;
                        comando.Parameters.Add("@Activo", SqlDbType.Bit).Value = activo;
                        comando.Parameters.Add("@AdministradorId", SqlDbType.Int).Value = administradorId;
                        if (comando.ExecuteNonQuery() == 0)
                            throw new InvalidOperationException("El contenido ya no existe.");
                    }

                    RegistrarAuditoria(
                        activo ? "ACTIVAR_CONTENIDO" : "DESACTIVAR_CONTENIDO",
                        "CONTENIDO",
                        contenidoId,
                        administradorId,
                        null,
                        conexion,
                        transaccion);
                    transaccion.Commit();
                }
            }
        }

        public static string EliminarContenidoArchivado(int contenidoId, int administradorId)
        {
            const string seleccionar = @"
                SELECT
                    Activo,
                    ISNULL(ArchivoRutaInterna, '') AS ArchivoRutaInterna
                FROM MiEspacio_Contenido WITH (UPDLOCK, HOLDLOCK)
                WHERE IdContenido = @IdContenido";
            const string eliminar = @"
                DELETE FROM MiEspacio_Progreso
                WHERE ContenidoId = @IdContenido;

                DELETE FROM MiEspacio_Contenido
                WHERE IdContenido = @IdContenido
                  AND Activo = 0;";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    bool activo;
                    string rutaArchivo;
                    using (SqlCommand comando = new SqlCommand(seleccionar, conexion, transaccion))
                    {
                        comando.Parameters.Add("@IdContenido", SqlDbType.Int).Value = contenidoId;
                        using (SqlDataReader lector = comando.ExecuteReader())
                        {
                            if (!lector.Read())
                                throw new InvalidOperationException("El contenido archivado ya no existe.");

                            activo = Convert.ToBoolean(lector["Activo"]);
                            rutaArchivo = Convert.ToString(lector["ArchivoRutaInterna"]);
                        }
                    }

                    if (activo)
                        throw new InvalidOperationException("Archiva el contenido antes de eliminarlo definitivamente.");

                    RegistrarAuditoria(
                        "ELIMINAR_CONTENIDO",
                        "CONTENIDO",
                        contenidoId,
                        administradorId,
                        "Eliminación definitiva desde la bandeja de archivados.",
                        conexion,
                        transaccion);

                    using (SqlCommand comando = new SqlCommand(eliminar, conexion, transaccion))
                    {
                        comando.Parameters.Add("@IdContenido", SqlDbType.Int).Value = contenidoId;
                        comando.ExecuteNonQuery();
                    }

                    transaccion.Commit();
                    return rutaArchivo;
                }
            }
        }

        public static DataTable ObtenerVacaciones(int? usuarioId, string estado)
        {
            const string query = @"
                SELECT TOP 250
                    V.IdVacacion,
                    V.UsuarioId,
                    ISNULL(
                        NULLIF(LTRIM(RTRIM(ISNULL(U.Apellidos, '') + ' ' + ISNULL(U.Nombres, ''))), ''),
                        ISNULL(NULLIF(U.usu_nombre, ''), U.usu_userName)
                    ) AS Colaborador,
                    ISNULL(V.FechaInicio, V.Fecha) AS FechaInicio,
                    V.FechaRetorno,
                    ISNULL(V.DiasSolicitados, 0) AS DiasSolicitados,
                    ISNULL(V.HorasSolicitadas, 0) AS HorasSolicitadas,
                    ISNULL(V.EstadoSolicitud, 'APROBADA') AS EstadoSolicitud,
                    ISNULL(V.Observacion, '') AS Observacion,
                    ISNULL(V.ComentarioRevision, '') AS ComentarioRevision,
                    ISNULL(V.Origen, 'ADMINISTRATIVO') AS Origen,
                    V.FechaRegistro
                FROM Administrativo_Vacaciones V
                LEFT JOIN Usuario U ON U.usu_secuencial = V.UsuarioId
                WHERE (@UsuarioId IS NULL OR V.UsuarioId = @UsuarioId)
                  AND (@Estado = '' OR V.EstadoSolicitud = @Estado)
                ORDER BY CASE WHEN V.EstadoSolicitud = 'PENDIENTE' THEN 0 ELSE 1 END,
                         V.FechaRegistro DESC,
                         V.IdVacacion DESC";

            return Consultar(
                query,
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = (object)usuarioId ?? DBNull.Value },
                new SqlParameter("@Estado", SqlDbType.NVarChar, 30) { Value = (estado ?? string.Empty).Trim().ToUpperInvariant() });
        }

        public static void ActualizarVacacion(
            int idVacacion,
            DateTime fechaInicio,
            DateTime fechaRetorno,
            decimal dias,
            decimal horas,
            string estado,
            string comentarioRevision,
            int administradorId)
        {
            const string query = @"
                UPDATE Administrativo_Vacaciones
                SET Fecha = @FechaInicio,
                    FechaInicio = @FechaInicio,
                    FechaRetorno = @FechaRetorno,
                    DiasSolicitados = @Dias,
                    HorasSolicitadas = @Horas,
                    EsPorHoras = CASE WHEN @Horas > 0 THEN 1 ELSE 0 END,
                    EstadoSolicitud = @Estado,
                    ComentarioRevision = @ComentarioRevision,
                    RevisadoPorId = @AdministradorId,
                    FechaRevision = GETDATE()
                WHERE IdVacacion = @IdVacacion";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    using (SqlCommand comando = new SqlCommand(query, conexion, transaccion))
                    {
                        comando.Parameters.Add("@IdVacacion", SqlDbType.Int).Value = idVacacion;
                        comando.Parameters.Add("@FechaInicio", SqlDbType.Date).Value = fechaInicio.Date;
                        comando.Parameters.Add("@FechaRetorno", SqlDbType.Date).Value = fechaRetorno.Date;
                        comando.Parameters.Add("@Dias", SqlDbType.Decimal).Value = dias;
                        comando.Parameters["@Dias"].Precision = 10;
                        comando.Parameters["@Dias"].Scale = 2;
                        comando.Parameters.Add("@Horas", SqlDbType.Decimal).Value = horas;
                        comando.Parameters["@Horas"].Precision = 10;
                        comando.Parameters["@Horas"].Scale = 2;
                        comando.Parameters.Add("@Estado", SqlDbType.NVarChar, 30).Value = estado;
                        AgregarTextoNullable(comando, "@ComentarioRevision", 600, comentarioRevision);
                        comando.Parameters.Add("@AdministradorId", SqlDbType.Int).Value = administradorId;
                        comando.ExecuteNonQuery();
                    }

                    RegistrarAuditoria(
                        "REVISAR_VACACION",
                        "VACACION",
                        idVacacion,
                        administradorId,
                        "Estado: " + estado + ". " + (comentarioRevision ?? string.Empty),
                        conexion,
                        transaccion);
                    transaccion.Commit();
                }
            }
        }

        public static DataTable ObtenerSolicitudes(int? usuarioId, string estado, string tipo)
        {
            const string query = @"
                SELECT TOP 250
                    N.IdNovedad,
                    N.UsuarioId,
                    ISNULL(
                        NULLIF(LTRIM(RTRIM(ISNULL(U.Apellidos, '') + ' ' + ISNULL(U.Nombres, ''))), ''),
                        ISNULL(NULLIF(U.usu_nombre, ''), U.usu_userName)
                    ) AS Colaborador,
                    N.TipoNovedad,
                    ISNULL(N.SubTipo, '') AS SubTipo,
                    N.FechaInicio,
                    N.FechaFin,
                    ISNULL(N.Observacion, '') AS Observacion,
                    ISNULL(N.Estado, 'PENDIENTE') AS Estado,
                    ISNULL(N.MinutosSolicitados, 0) AS MinutosSolicitados,
                    ISNULL(N.MinutosAprobados, 0) AS MinutosAprobados,
                    ISNULL(N.ComentarioRevision, '') AS ComentarioRevision,
                    N.FechaRegistro
                FROM Asistencia_Novedades N
                LEFT JOIN Usuario U ON U.usu_secuencial = N.UsuarioId
                WHERE N.Origen = 'MI_ESPACIO'
                  AND (@UsuarioId IS NULL OR N.UsuarioId = @UsuarioId)
                  AND (@Estado = '' OR N.Estado = @Estado)
                  AND (@Tipo = '' OR N.TipoNovedad = @Tipo)
                ORDER BY CASE WHEN N.Estado = 'PENDIENTE' THEN 0 ELSE 1 END,
                         N.FechaRegistro DESC,
                         N.IdNovedad DESC";

            return Consultar(
                query,
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = (object)usuarioId ?? DBNull.Value },
                new SqlParameter("@Estado", SqlDbType.NVarChar, 30) { Value = (estado ?? string.Empty).Trim().ToUpperInvariant() },
                new SqlParameter("@Tipo", SqlDbType.NVarChar, 80) { Value = (tipo ?? string.Empty).Trim().ToUpperInvariant() });
        }

        public static void RevisarSolicitud(
            int idNovedad,
            string estado,
            int minutosAprobados,
            string comentarioRevision,
            int administradorId)
        {
            const string query = @"
                UPDATE Asistencia_Novedades
                SET Estado = @Estado,
                    AprobadoPor = @AdministradorId,
                    MinutosAprobados = @MinutosAprobados,
                    DiferenciaMinutos = ABS(ISNULL(MinutosSolicitados, 0) - @MinutosAprobados),
                    ComentarioRevision = @ComentarioRevision,
                    FechaRevision = GETDATE()
                WHERE IdNovedad = @IdNovedad
                  AND Origen = 'MI_ESPACIO'";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    using (SqlCommand comando = new SqlCommand(query, conexion, transaccion))
                    {
                        comando.Parameters.Add("@IdNovedad", SqlDbType.Int).Value = idNovedad;
                        comando.Parameters.Add("@Estado", SqlDbType.NVarChar, 30).Value = estado;
                        comando.Parameters.Add("@AdministradorId", SqlDbType.Int).Value = administradorId;
                        comando.Parameters.Add("@MinutosAprobados", SqlDbType.Int).Value = Math.Max(0, minutosAprobados);
                        AgregarTextoNullable(comando, "@ComentarioRevision", 600, comentarioRevision);
                        if (comando.ExecuteNonQuery() == 0)
                            throw new InvalidOperationException("La solicitud no existe o no proviene de Mi Espacio.");
                    }

                    RegistrarAuditoria(
                        "REVISAR_SOLICITUD",
                        "SOLICITUD",
                        idNovedad,
                        administradorId,
                        "Estado: " + estado + ". " + (comentarioRevision ?? string.Empty),
                        conexion,
                        transaccion);
                    transaccion.Commit();
                }
            }
        }

        public static DataTable ObtenerCumplimientos(int? usuarioId, string estado, string tipo)
        {
            const string query = @"
                SELECT TOP 300
                    C.IdContenido,
                    U.usu_secuencial AS UsuarioId,
                    ISNULL(
                        NULLIF(LTRIM(RTRIM(ISNULL(U.Apellidos, '') + ' ' + ISNULL(U.Nombres, ''))), ''),
                        ISNULL(NULLIF(U.usu_nombre, ''), U.usu_userName)
                    ) AS Colaborador,
                    C.Titulo AS Contenido,
                    C.TipoContenido,
                    C.TipoSeguimiento,
                    ISNULL(P.Estado, 'PENDIENTE') AS Estado,
                    P.FechaPrimeraApertura,
                    P.FechaCumplimiento,
                    C.FechaLimite,
                    ISNULL(P.ComentarioColaborador, '') AS ComentarioColaborador,
                    ISNULL(P.ComentarioRevision, '') AS ComentarioRevision
                FROM MiEspacio_Contenido C
                INNER JOIN Usuario U
                    ON C.UsuarioId = U.usu_secuencial
                    OR
                    (
                        C.UsuarioId IS NULL
                        AND (C.TipoUsuarioId IS NULL OR C.TipoUsuarioId = U.tipoUsuario)
                        AND
                        (
                            NULLIF(LTRIM(RTRIM(C.Area)), '') IS NULL
                            OR EXISTS
                            (
                                SELECT 1
                                FROM Administrativo_FichaPersonal F
                                WHERE F.UsuarioId = U.usu_secuencial
                                  AND LTRIM(RTRIM(ISNULL(F.Area, ''))) = LTRIM(RTRIM(C.Area))
                            )
                        )
                    )
                LEFT JOIN MiEspacio_Progreso P
                    ON P.ContenidoId = C.IdContenido
                   AND P.UsuarioId = U.usu_secuencial
                WHERE C.Activo = 1
                  AND C.TipoSeguimiento <> 'NINGUNO'
                  AND (@UsuarioId IS NULL OR U.usu_secuencial = @UsuarioId)
                  AND (@Estado = '' OR ISNULL(P.Estado, 'PENDIENTE') = @Estado)
                  AND (@Tipo = '' OR C.TipoContenido = @Tipo)
                ORDER BY
                    CASE ISNULL(P.Estado, 'PENDIENTE')
                        WHEN 'PENDIENTE_REVISION' THEN 0
                        WHEN 'PENDIENTE' THEN 1
                        WHEN 'EN_PROGRESO' THEN 2
                        WHEN 'RECHAZADO' THEN 3
                        ELSE 4
                    END,
                    C.FechaLimite,
                    C.IdContenido DESC";

            return Consultar(
                query,
                new SqlParameter("@UsuarioId", SqlDbType.Int) { Value = (object)usuarioId ?? DBNull.Value },
                new SqlParameter("@Estado", SqlDbType.NVarChar, 30) { Value = (estado ?? string.Empty).Trim().ToUpperInvariant() },
                new SqlParameter("@Tipo", SqlDbType.NVarChar, 30) { Value = (tipo ?? string.Empty).Trim().ToUpperInvariant() });
        }

        public static void RevisarCumplimiento(
            int contenidoId,
            int usuarioId,
            string estado,
            string comentarioRevision,
            int administradorId)
        {
            const string query = @"
                UPDATE MiEspacio_Progreso
                SET Estado = @Estado,
                    RevisadoPorId = @AdministradorId,
                    FechaRevision = GETDATE(),
                    FechaCumplimiento = CASE WHEN @Estado = 'COMPLETADO' THEN GETDATE() ELSE FechaCumplimiento END,
                    ComentarioRevision = @ComentarioRevision,
                    FechaActualizacion = GETDATE()
                WHERE ContenidoId = @ContenidoId
                  AND UsuarioId = @UsuarioId
                  AND Estado = 'PENDIENTE_REVISION'";

            using (SqlConnection conexion = new SqlConnection(GetConnectionString()))
            {
                conexion.Open();
                using (SqlTransaction transaccion = conexion.BeginTransaction())
                {
                    using (SqlCommand comando = new SqlCommand(query, conexion, transaccion))
                    {
                        comando.Parameters.Add("@ContenidoId", SqlDbType.Int).Value = contenidoId;
                        comando.Parameters.Add("@UsuarioId", SqlDbType.Int).Value = usuarioId;
                        comando.Parameters.Add("@Estado", SqlDbType.NVarChar, 30).Value = estado;
                        comando.Parameters.Add("@AdministradorId", SqlDbType.Int).Value = administradorId;
                        AgregarTextoNullable(comando, "@ComentarioRevision", 600, comentarioRevision);
                        if (comando.ExecuteNonQuery() == 0)
                            throw new InvalidOperationException("La acción ya fue revisada o no está pendiente.");
                    }

                    RegistrarAuditoria(
                        "REVISAR_CUMPLIMIENTO",
                        "CONTENIDO",
                        contenidoId,
                        administradorId,
                        "Colaborador " + usuarioId + ". Estado: " + estado + ". " + (comentarioRevision ?? string.Empty),
                        conexion,
                        transaccion);
                    transaccion.Commit();
                }
            }
        }

        private static void AgregarTextoNullable(SqlCommand comando, string nombre, int longitud, string valor)
        {
            comando.Parameters.Add(nombre, SqlDbType.NVarChar, longitud).Value =
                string.IsNullOrWhiteSpace(valor) ? (object)DBNull.Value : valor.Trim();
        }

        private static void RegistrarAuditoria(
            string accion,
            string entidad,
            int entidadId,
            int administradorId,
            string detalle,
            SqlConnection conexion,
            SqlTransaction transaccion)
        {
            const string query = @"
                INSERT INTO MiEspacio_Auditoria
                    (Accion, Entidad, EntidadId, UsuarioActorId, Detalle, FechaRegistro)
                VALUES
                    (@Accion, @Entidad, @EntidadId, @UsuarioActorId, @Detalle, GETDATE())";

            using (SqlCommand comando = new SqlCommand(query, conexion, transaccion))
            {
                comando.Parameters.Add("@Accion", SqlDbType.NVarChar, 80).Value = accion;
                comando.Parameters.Add("@Entidad", SqlDbType.NVarChar, 40).Value = entidad;
                comando.Parameters.Add("@EntidadId", SqlDbType.Int).Value = entidadId;
                comando.Parameters.Add("@UsuarioActorId", SqlDbType.Int).Value = administradorId;
                AgregarTextoNullable(comando, "@Detalle", 1000, detalle);
                comando.ExecuteNonQuery();
            }
        }
    }
}
