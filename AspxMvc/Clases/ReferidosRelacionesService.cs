using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;

namespace AspxMvc.Clases
{
    /// <summary>
    /// Fuente unica de verdad para relaciones de referidos en CRM Numeros.
    /// Orientacion interna obligatoria: REFERENTE -> recomienda -> REFERIDO.
    ///   - Cuando se registra/edita un cliente (Carlos) y se selecciona a Maria en "NOMBRE DEL REFERIDO":
    ///       Carlos = ReferidoClienteId (ClienteId)
    ///       Maria  = Referente (CLIENTE, ASESOR o EXTERNO)
    /// Fechas automaticas en servidor: FechaCaducidad = FechaIngreso + 365 dias.
    /// </summary>
    public static class ReferidosRelacionesService
    {
        public const string TipoNinguno = "";
        public const string TipoCliente = "CLIENTE";
        public const string TipoAsesor = "ASESOR";
        public const string TipoExterno = "EXTERNO";
        public const int DiasVigenciaRelacion = 365;

        private static string CadenaConexion
        {
            get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; }
        }

        public static bool EstructuraDisponible()
        {
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(
                "SELECT CASE WHEN OBJECT_ID('dbo.GTReferidoExterno','U') IS NOT NULL AND OBJECT_ID('dbo.GTReferidoRelacion','U') IS NOT NULL THEN 1 ELSE 0 END", cn))
            {
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        public static bool TieneColumnasReferenteExternoEHistorial()
        {
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
                SELECT CASE WHEN COL_LENGTH('dbo.GTReferidoRelacion','ReferenteExternoId') IS NOT NULL
                             AND COL_LENGTH('dbo.GTReferidoRelacion','FechaIngresoRelacion') IS NOT NULL
                             AND COL_LENGTH('dbo.GTReferidoRelacion','FechaCaducidadRelacion') IS NOT NULL
                            THEN 1 ELSE 0 END;", cn))
            {
                cn.Open();
                return Convert.ToInt32(cmd.ExecuteScalar()) == 1;
            }
        }

        public sealed class ResumenReferenteCliente
        {
            public bool TieneReferente { get; set; }
            public int? RelacionId { get; set; }
            public string TipoReferenteCodigo { get; set; }
            public string TipoReferente { get; set; }
            public int? ReferenteClienteId { get; set; }
            public int? ReferenteVendedorId { get; set; }
            public int? ReferenteExternoId { get; set; }
            public string ReferenteNombre { get; set; }
            public string ReferenteIdentificacion { get; set; }
            public string Parentesco { get; set; }
            public DateTime? FechaIngresoReferido { get; set; }
            public DateTime? FechaCaducidadReferido { get; set; }
            public string EstadoVigencia { get; set; }
        }

        public static ResumenReferenteCliente ObtenerResumenReferenteDeCliente(int clienteId)
        {
            var res = new ResumenReferenteCliente
            {
                TieneReferente = false,
                TipoReferenteCodigo = TipoNinguno,
                ReferenteNombre = "Sin referente",
                TipoReferente = "—",
                EstadoVigencia = "Sin referente"
            };
            if (clienteId <= 0) return res;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();

                bool estDisp = false;
                bool extHist = false;
                using (var cmdMeta = new SqlCommand(@"
                    SELECT CASE WHEN OBJECT_ID('dbo.GTReferidoExterno','U') IS NOT NULL AND OBJECT_ID('dbo.GTReferidoRelacion','U') IS NOT NULL THEN 1 ELSE 0 END AS Est,
                           CASE WHEN COL_LENGTH('dbo.GTReferidoRelacion','ReferenteExternoId') IS NOT NULL
                                 AND COL_LENGTH('dbo.GTReferidoRelacion','FechaIngresoRelacion') IS NOT NULL
                                 AND COL_LENGTH('dbo.GTReferidoRelacion','FechaCaducidadRelacion') IS NOT NULL THEN 1 ELSE 0 END AS Ext;", cn))
                using (var rdM = cmdMeta.ExecuteReader())
                {
                    if (rdM.Read())
                    {
                        estDisp = Convert.ToInt32(rdM["Est"]) == 1;
                        extHist = Convert.ToInt32(rdM["Ext"]) == 1;
                    }
                }

                if (estDisp)
                {
                    string sql = extHist ? @"
                        SELECT TOP 1 r.Id, r.TipoReferente,
                               r.ReferenteClienteId, r.ReferenteVendedorId, r.ReferenteExternoId,
                               CASE WHEN r.TipoReferente = 'CLIENTE' THEN refeC.nombreRazonSocial
                                    WHEN r.TipoReferente = 'ASESOR'  THEN refeV.nombre
                                    ELSE refeE.NombreCompleto END AS ReferenteNombre,
                               CASE WHEN r.TipoReferente = 'CLIENTE' THEN ISNULL(refeC.numeroIdentificacion, '')
                                    WHEN r.TipoReferente = 'ASESOR'  THEN ISNULL(refeV.cedula, '')
                                    ELSE ISNULL(refeE.Identificacion, '') END AS ReferenteIdentificacion,
                               r.Parentesco,
                               r.FechaIngresoRelacion,
                               r.FechaCaducidadRelacion,
                               r.FechaRegistro
                        FROM dbo.GTReferidoRelacion r
                        LEFT JOIN dbo.CLIENTES refeC ON refeC.codCliente = r.ReferenteClienteId
                        LEFT JOIN dbo.VENDEDOR refeV ON refeV.sec = r.ReferenteVendedorId
                        LEFT JOIN dbo.GTReferidoExterno refeE ON refeE.Id = r.ReferenteExternoId
                        LEFT JOIN dbo.GTReferidoExterno extRefd ON extRefd.Id = r.ReferidoExternoId
                        WHERE r.Estado IN ('ACTIVO', 'VINCULADO')
                          AND (
                              (r.TipoReferido = 'CLIENTE' AND r.ReferidoClienteId = @cli) OR
                              (r.TipoReferido = 'EXTERNO' AND extRefd.ClienteVinculadoId = @cli)
                          )
                        ORDER BY r.Id DESC;" : @"
                        SELECT TOP 1 r.Id, r.TipoReferente,
                               r.ReferenteClienteId, r.ReferenteVendedorId, CAST(NULL AS INT) AS ReferenteExternoId,
                               CASE WHEN r.TipoReferente = 'CLIENTE' THEN refeC.nombreRazonSocial
                                    ELSE refeV.nombre END AS ReferenteNombre,
                               CASE WHEN r.TipoReferente = 'CLIENTE' THEN ISNULL(refeC.numeroIdentificacion, '')
                                    ELSE ISNULL(refeV.cedula, '') END AS ReferenteIdentificacion,
                               r.Parentesco,
                               CAST(NULL AS DATE) AS FechaIngresoRelacion,
                               CAST(NULL AS DATE) AS FechaCaducidadRelacion,
                               r.FechaRegistro
                        FROM dbo.GTReferidoRelacion r
                        LEFT JOIN dbo.CLIENTES refeC ON refeC.codCliente = r.ReferenteClienteId
                        LEFT JOIN dbo.VENDEDOR refeV ON refeV.sec = r.ReferenteVendedorId
                        LEFT JOIN dbo.GTReferidoExterno extRefd ON extRefd.Id = r.ReferidoExternoId
                        WHERE r.Estado IN ('ACTIVO', 'VINCULADO')
                          AND (
                              (r.TipoReferido = 'CLIENTE' AND r.ReferidoClienteId = @cli) OR
                              (r.TipoReferido = 'EXTERNO' AND extRefd.ClienteVinculadoId = @cli)
                          )
                        ORDER BY r.Id DESC;";

                    using (var cmdR = new SqlCommand(sql, cn))
                    {
                        cmdR.Parameters.Add("@cli", SqlDbType.Int).Value = clienteId;
                        using (var rd = cmdR.ExecuteReader())
                        {
                            if (rd.Read())
                            {
                                string tipo = Convert.ToString(rd["TipoReferente"] ?? string.Empty).Trim().ToUpperInvariant();
                                string nombre = Convert.ToString(rd["ReferenteNombre"] ?? string.Empty).Trim();
                                if (!string.IsNullOrEmpty(nombre))
                                {
                                    res.TieneReferente = true;
                                    res.RelacionId = Convert.ToInt32(rd["Id"]);
                                    res.TipoReferenteCodigo = tipo;
                                    res.ReferenteNombre = nombre;
                                    res.ReferenteIdentificacion = Convert.ToString(rd["ReferenteIdentificacion"] ?? string.Empty).Trim();
                                    res.Parentesco = Convert.ToString(rd["Parentesco"] ?? string.Empty).Trim();
                                    res.ReferenteClienteId = rd["ReferenteClienteId"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["ReferenteClienteId"]);
                                    res.ReferenteVendedorId = rd["ReferenteVendedorId"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["ReferenteVendedorId"]);
                                    res.ReferenteExternoId = rd["ReferenteExternoId"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["ReferenteExternoId"]);
                                    res.TipoReferente = tipo == TipoCliente ? "Cliente registrado"
                                        : (tipo == TipoAsesor ? "Asesor"
                                        : (tipo == TipoExterno ? "Persona externa" : tipo));
                                    if (rd["FechaIngresoRelacion"] != DBNull.Value)
                                        res.FechaIngresoReferido = Convert.ToDateTime(rd["FechaIngresoRelacion"]).Date;
                                    if (rd["FechaCaducidadRelacion"] != DBNull.Value)
                                        res.FechaCaducidadReferido = Convert.ToDateTime(rd["FechaCaducidadRelacion"]).Date;
                                }
                            }
                        }
                    }
                }

                // Fallback solo para fechas heredadas si la relacion no trae fechas propias
                if (!res.FechaIngresoReferido.HasValue || !res.FechaCaducidadReferido.HasValue)
                {
                    using (var cmdC = new SqlCommand(@"
                        SELECT fechaIngresoReferido, fechaCaducidadReferido
                        FROM dbo.CLIENTES
                        WHERE codCliente = @cli;", cn))
                    {
                        cmdC.Parameters.Add("@cli", SqlDbType.Int).Value = clienteId;
                        using (var rd = cmdC.ExecuteReader())
                        {
                            if (rd.Read())
                            {
                                if (!res.FechaIngresoReferido.HasValue && rd["fechaIngresoReferido"] != DBNull.Value)
                                    res.FechaIngresoReferido = Convert.ToDateTime(rd["fechaIngresoReferido"]).Date;
                                if (!res.FechaCaducidadReferido.HasValue && rd["fechaCaducidadReferido"] != DBNull.Value)
                                    res.FechaCaducidadReferido = Convert.ToDateTime(rd["fechaCaducidadReferido"]).Date;
                            }
                        }
                    }
                }
            }

            if (res.TieneReferente || res.FechaCaducidadReferido.HasValue || res.FechaIngresoReferido.HasValue)
            {
                if (!res.FechaCaducidadReferido.HasValue)
                    res.EstadoVigencia = "No registrada";
                else if (res.FechaCaducidadReferido.Value >= DateTime.Today)
                    res.EstadoVigencia = "Vigente";
                else
                    res.EstadoVigencia = "Caducado";
            }
            return res;
        }

        public static DataTable ListarClientesActivos()
        {
            var dt = new DataTable();
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
                SELECT codCliente,
                       CASE WHEN NULLIF(LTRIM(RTRIM(ISNULL(numeroIdentificacion,''))),'') IS NOT NULL
                            THEN LTRIM(RTRIM(numeroIdentificacion)) + ' - ' + LTRIM(RTRIM(ISNULL(nombreRazonSocial,'')))
                            ELSE LTRIM(RTRIM(ISNULL(nombreRazonSocial,''))) END AS Etiqueta,
                       nombreRazonSocial, numeroIdentificacion
                FROM dbo.CLIENTES
                WHERE estado = 'A'
                ORDER BY nombreRazonSocial;", cn))
            using (var da = new SqlDataAdapter(cmd))
            {
                da.Fill(dt);
            }
            return dt;
        }

        public static DataTable ListarAsesoresActivos()
        {
            var dt = new DataTable();
            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
                SELECT sec AS VendedorId,
                       nombre + CASE WHEN NULLIF(LTRIM(RTRIM(ISNULL(cedula,''))),'') IS NOT NULL THEN ' (' + LTRIM(RTRIM(cedula)) + ')' ELSE '' END AS Etiqueta,
                       nombre, cedula
                FROM dbo.VENDEDOR
                WHERE estado = 'S'
                ORDER BY nombre;", cn))
            using (var da = new SqlDataAdapter(cmd))
            {
                da.Fill(dt);
            }
            return dt;
        }

        public static DataTable ListarExternosActivos()
        {
            var dt = new DataTable();
            if (!EstructuraDisponible()) return dt;

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
                SELECT Id,
                       NombreCompleto + CASE WHEN NULLIF(LTRIM(RTRIM(ISNULL(Identificacion,''))),'') IS NOT NULL THEN ' (' + LTRIM(RTRIM(Identificacion)) + ')' ELSE '' END AS Etiqueta,
                       NombreCompleto, Identificacion, Telefono, Correo
                FROM dbo.GTReferidoExterno
                WHERE Estado IN ('ACTIVO', 'VINCULADO')
                ORDER BY NombreCompleto;", cn))
            using (var da = new SqlDataAdapter(cmd))
            {
                da.Fill(dt);
            }
            return dt;
        }

        /// <summary>
        /// Busca candidatos unificados (Clientes activos, Asesores activos y Personas externas)
        /// por nombre o identificacion para el autocomplete de "NOMBRE DEL REFERIDO".
        /// Si termino esta vacio, devuelve los primeros clientes activos para el despliegue inicial al clic.
        /// </summary>
        public static DataTable BuscarCandidatosReferente(string termino, int excluirClienteId, int maxResultados = 20)
        {
            var dt = new DataTable();
            string q = (termino ?? string.Empty).Trim();
            while (q.Contains("  ")) q = q.Replace("  ", " ");
            if (maxResultados <= 0 || maxResultados > 50) maxResultados = 20;

            bool tieneExt = EstructuraDisponible();
            using (var cn = new SqlConnection(CadenaConexion))
            {
                if (q.Length == 0)
                {
                    // Carga inicial al hacer clic: clientes activos deduplicados por (Identificacion, Nombre)
                    using (var cmd = new SqlCommand(@"
                        WITH ClientesUnicos AS (
                            SELECT c.codCliente AS Id,
                                   LTRIM(RTRIM(ISNULL(c.nombreRazonSocial,''))) AS Nombre,
                                   LTRIM(RTRIM(ISNULL(c.numeroIdentificacion,''))) AS Identificacion,
                                   ROW_NUMBER() OVER (
                                       PARTITION BY CASE WHEN NULLIF(LTRIM(RTRIM(ISNULL(c.numeroIdentificacion,''))),'') IS NOT NULL
                                                         THEN LTRIM(RTRIM(c.numeroIdentificacion)) + '|' + UPPER(LTRIM(RTRIM(ISNULL(c.nombreRazonSocial,''))))
                                                         ELSE 'COD|' + CAST(c.codCliente AS VARCHAR(20)) END
                                       ORDER BY c.codCliente ASC
                                   ) AS rn
                            FROM dbo.CLIENTES c
                            WHERE c.estado = 'A'
                              AND NULLIF(LTRIM(RTRIM(ISNULL(c.nombreRazonSocial,''))), '') IS NOT NULL
                              AND (@excluir <= 0 OR c.codCliente <> @excluir)
                        )
                        SELECT TOP (@top) 'CLIENTE' AS Tipo, 'Cliente registrado' AS TipoLabel, Id, Nombre, Identificacion
                        FROM ClientesUnicos
                        WHERE rn = 1
                        ORDER BY Nombre;", cn))
                    {
                        cmd.Parameters.Add("@top", SqlDbType.Int).Value = maxResultados;
                        cmd.Parameters.Add("@excluir", SqlDbType.Int).Value = excluirClienteId;
                        using (var da = new SqlDataAdapter(cmd)) { da.Fill(dt); }
                    }
                    return dt;
                }

                string like = "%" + q + "%";
                string sql = tieneExt ? @"
                    WITH ClientesUnicos AS (
                        SELECT c.codCliente AS Id,
                               LTRIM(RTRIM(ISNULL(c.nombreRazonSocial,''))) AS Nombre,
                               LTRIM(RTRIM(ISNULL(c.numeroIdentificacion,''))) AS Identificacion,
                               ROW_NUMBER() OVER (
                                   PARTITION BY CASE WHEN NULLIF(LTRIM(RTRIM(ISNULL(c.numeroIdentificacion,''))),'') IS NOT NULL
                                                     THEN LTRIM(RTRIM(c.numeroIdentificacion)) + '|' + UPPER(LTRIM(RTRIM(ISNULL(c.nombreRazonSocial,''))))
                                                     ELSE 'COD|' + CAST(c.codCliente AS VARCHAR(20)) END
                                   ORDER BY c.codCliente ASC
                               ) AS rn
                        FROM dbo.CLIENTES c
                        WHERE c.estado = 'A'
                          AND (@excluir <= 0 OR c.codCliente <> @excluir)
                          AND (c.nombreRazonSocial LIKE @q OR c.numeroIdentificacion LIKE @q)
                    )
                    SELECT TOP (@top) * FROM (
                        SELECT 'CLIENTE' AS Tipo, 'Cliente registrado' AS TipoLabel, Id, Nombre, Identificacion, 1 AS Prioridad
                        FROM ClientesUnicos WHERE rn = 1

                        UNION ALL

                        SELECT 'ASESOR' AS Tipo, 'Asesor registrado' AS TipoLabel, v.sec AS Id,
                               LTRIM(RTRIM(ISNULL(v.nombre,''))) AS Nombre,
                               LTRIM(RTRIM(ISNULL(v.cedula,''))) AS Identificacion,
                               2 AS Prioridad
                        FROM dbo.VENDEDOR v
                        WHERE v.estado = 'S'
                          AND (v.nombre LIKE @q OR v.cedula LIKE @q)

                        UNION ALL

                        SELECT 'EXTERNO' AS Tipo, 'Persona externa' AS TipoLabel, e.Id AS Id,
                               LTRIM(RTRIM(ISNULL(e.NombreCompleto,''))) AS Nombre,
                               LTRIM(RTRIM(ISNULL(e.Identificacion,''))) AS Identificacion,
                               3 AS Prioridad
                        FROM dbo.GTReferidoExterno e
                        WHERE e.Estado IN ('ACTIVO', 'VINCULADO')
                          AND (e.NombreCompleto LIKE @q OR e.Identificacion LIKE @q)
                    ) u
                    ORDER BY u.Prioridad, u.Nombre;" : @"
                    WITH ClientesUnicos AS (
                        SELECT c.codCliente AS Id,
                               LTRIM(RTRIM(ISNULL(c.nombreRazonSocial,''))) AS Nombre,
                               LTRIM(RTRIM(ISNULL(c.numeroIdentificacion,''))) AS Identificacion,
                               ROW_NUMBER() OVER (
                                   PARTITION BY CASE WHEN NULLIF(LTRIM(RTRIM(ISNULL(c.numeroIdentificacion,''))),'') IS NOT NULL
                                                     THEN LTRIM(RTRIM(c.numeroIdentificacion)) + '|' + UPPER(LTRIM(RTRIM(ISNULL(c.nombreRazonSocial,''))))
                                                     ELSE 'COD|' + CAST(c.codCliente AS VARCHAR(20)) END
                                   ORDER BY c.codCliente ASC
                               ) AS rn
                        FROM dbo.CLIENTES c
                        WHERE c.estado = 'A'
                          AND (@excluir <= 0 OR c.codCliente <> @excluir)
                          AND (c.nombreRazonSocial LIKE @q OR c.numeroIdentificacion LIKE @q)
                    )
                    SELECT TOP (@top) * FROM (
                        SELECT 'CLIENTE' AS Tipo, 'Cliente registrado' AS TipoLabel, Id, Nombre, Identificacion, 1 AS Prioridad
                        FROM ClientesUnicos WHERE rn = 1

                        UNION ALL

                        SELECT 'ASESOR' AS Tipo, 'Asesor registrado' AS TipoLabel, v.sec AS Id,
                               LTRIM(RTRIM(ISNULL(v.nombre,''))) AS Nombre,
                               LTRIM(RTRIM(ISNULL(v.cedula,''))) AS Identificacion,
                               2 AS Prioridad
                        FROM dbo.VENDEDOR v
                        WHERE v.estado = 'S'
                          AND (v.nombre LIKE @q OR v.cedula LIKE @q)
                    ) u
                    ORDER BY u.Prioridad, u.Nombre;";

                using (var cmd = new SqlCommand(sql, cn))
                {
                    cmd.Parameters.Add("@top", SqlDbType.Int).Value = maxResultados;
                    cmd.Parameters.Add("@excluir", SqlDbType.Int).Value = excluirClienteId;
                    cmd.Parameters.Add("@q", SqlDbType.VarChar, 200).Value = like;
                    using (var da = new SqlDataAdapter(cmd)) { da.Fill(dt); }
                }
            }
            return dt;
        }

        /// <summary>
        /// Registra una persona externa exclusivamente en dbo.GTReferidoExterno (NUNCA en dbo.CLIENTES).
        /// Evita duplicados por identificacion normalizada o nombre exacto.
        /// </summary>
        public static bool CrearReferidoExterno(
            string nombreCompleto,
            string identificacion,
            string telefono,
            string correo,
            string observacion,
            int usuarioId,
            out int externoId,
            out string nombreFinal,
            out string mensaje)
        {
            externoId = 0;
            nombreFinal = string.Empty;
            mensaje = string.Empty;

            if (!EstructuraDisponible())
            {
                mensaje = "La tabla dbo.GTReferidoExterno no está disponible.";
                return false;
            }
            string nom = (nombreCompleto ?? string.Empty).Trim().ToUpperInvariant();
            while (nom.Contains("  ")) nom = nom.Replace("  ", " ");
            if (nom.Length < 2)
            {
                mensaje = "Ingrese el nombre completo de la persona externa.";
                return false;
            }
            string idNorm = (identificacion ?? string.Empty).Trim();

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    // Verificar duplicado por identificacion o nombre exacto
                    using (var cmdChk = new SqlCommand(@"
                        SELECT TOP 1 Id, NombreCompleto
                        FROM dbo.GTReferidoExterno WITH (UPDLOCK, HOLDLOCK)
                        WHERE (@id <> '' AND LTRIM(RTRIM(ISNULL(Identificacion,''))) = @id)
                           OR (@id = '' AND UPPER(LTRIM(RTRIM(NombreCompleto))) = @nom);", cn, tx))
                    {
                        cmdChk.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = idNorm;
                        cmdChk.Parameters.Add("@nom", SqlDbType.VarChar, 200).Value = nom;
                        using (var rd = cmdChk.ExecuteReader())
                        {
                            if (rd.Read())
                            {
                                externoId = Convert.ToInt32(rd["Id"]);
                                nombreFinal = Convert.ToString(rd["NombreCompleto"]).Trim();
                                mensaje = "Ya existía este referido externo y se seleccionó automáticamente.";
                                tx.Commit();
                                return true;
                            }
                        }
                    }

                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.GTReferidoExterno (NombreCompleto, Identificacion, Telefono, Correo, Observacion, Estado, UsuarioRegistroId)
                        OUTPUT INSERTED.Id
                        VALUES (@nom, @id, @tel, @cor, @obs, 'ACTIVO', @usr);", cn, tx))
                    {
                        cmdIns.Parameters.Add("@nom", SqlDbType.VarChar, 200).Value = nom;
                        cmdIns.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = string.IsNullOrEmpty(idNorm) ? (object)DBNull.Value : idNorm;
                        cmdIns.Parameters.Add("@tel", SqlDbType.VarChar, 50).Value = string.IsNullOrWhiteSpace(telefono) ? (object)DBNull.Value : telefono.Trim();
                        cmdIns.Parameters.Add("@cor", SqlDbType.VarChar, 150).Value = string.IsNullOrWhiteSpace(correo) ? (object)DBNull.Value : correo.Trim();
                        cmdIns.Parameters.Add("@obs", SqlDbType.VarChar, 500).Value = string.IsNullOrWhiteSpace(observacion) ? (object)DBNull.Value : observacion.Trim();
                        cmdIns.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId > 0 ? (object)usuarioId : DBNull.Value;
                        externoId = Convert.ToInt32(cmdIns.ExecuteScalar());
                    }

                    tx.Commit();
                    nombreFinal = nom;
                    mensaje = "Persona externa registrada y seleccionada correctamente.";
                    return true;
                }
            }
        }

        public static DataTable ConsultarRelaciones(int? clienteId, string tipoReferidoFiltro)
        {
            var dt = new DataTable();
            if (!EstructuraDisponible()) return dt;

            bool extHist = TieneColumnasReferenteExternoEHistorial();
            string sql = extHist ? @"
                SELECT r.Id, r.ClienteId, r.TipoReferente,
                       CASE WHEN r.TipoReferente = 'CLIENTE' THEN refeC.nombreRazonSocial
                            WHEN r.TipoReferente = 'ASESOR'  THEN refeV.nombre
                            ELSE refeE.NombreCompleto END AS ReferenteNombre,
                       CASE WHEN r.TipoReferente = 'CLIENTE' THEN ISNULL(refeC.numeroIdentificacion, '')
                            WHEN r.TipoReferente = 'ASESOR'  THEN ISNULL(refeV.cedula, '')
                            ELSE ISNULL(refeE.Identificacion, '') END AS ReferenteIdentificacion,
                       r.TipoReferido,
                       COALESCE(r.ReferidoClienteId, ext.ClienteVinculadoId) AS ReferidoClienteRealId,
                       CASE WHEN r.TipoReferido = 'CLIENTE' THEN refdC.nombreRazonSocial
                            WHEN r.TipoReferido = 'ASESOR'  THEN refdV.nombre
                            ELSE ext.NombreCompleto END AS ReferidoNombre,
                       CASE WHEN r.TipoReferido = 'CLIENTE' THEN ISNULL(refdC.numeroIdentificacion, '')
                            WHEN r.TipoReferido = 'ASESOR'  THEN ISNULL(refdV.cedula, '')
                            ELSE ISNULL(ext.Identificacion, '') END AS ReferidoIdentificacion,
                       r.ReferidoExternoId,
                       r.ReferenteExternoId,
                       COALESCE(ext.Telefono, refeE.Telefono) AS ExternoTelefono,
                       COALESCE(ext.Correo, refeE.Correo) AS ExternoCorreo,
                       ext.ClienteVinculadoId,
                       r.Parentesco, r.Observacion, r.Estado,
                       r.FechaIngresoRelacion,
                       r.FechaCaducidadRelacion,
                       CASE WHEN r.Estado IN ('INACTIVO', 'ANULADO') THEN 'Histórico'
                            WHEN r.FechaCaducidadRelacion IS NULL THEN 'Sin fecha'
                            WHEN r.FechaCaducidadRelacion >= CAST(GETDATE() AS DATE) THEN 'Vigente'
                            ELSE 'Caducado' END AS EstadoVigencia,
                       r.FechaRegistro,
                       ISNULL(u.usu_nombre, 'Sistema') AS UsuarioNombre
                FROM dbo.GTReferidoRelacion r
                LEFT JOIN dbo.CLIENTES refeC ON refeC.codCliente = r.ReferenteClienteId
                LEFT JOIN dbo.VENDEDOR refeV ON refeV.sec = r.ReferenteVendedorId
                LEFT JOIN dbo.GTReferidoExterno refeE ON refeE.Id = r.ReferenteExternoId
                LEFT JOIN dbo.CLIENTES refdC ON refdC.codCliente = r.ReferidoClienteId
                LEFT JOIN dbo.VENDEDOR refdV ON refdV.sec = r.ReferidoVendedorId
                LEFT JOIN dbo.GTReferidoExterno ext ON ext.Id = r.ReferidoExternoId
                LEFT JOIN dbo.Usuario u ON u.usu_secuencial = r.UsuarioRegistroId
                WHERE (@clienteId IS NULL OR r.ClienteId = @clienteId OR r.ReferenteClienteId = @clienteId OR r.ReferidoClienteId = @clienteId OR ext.ClienteVinculadoId = @clienteId)
                  AND (@tipo = '' OR r.TipoReferente = @tipo OR r.TipoReferido = @tipo)
                ORDER BY r.Id DESC;" : @"
                SELECT r.Id, r.ClienteId, r.TipoReferente,
                       CASE WHEN r.TipoReferente = 'CLIENTE' THEN refeC.nombreRazonSocial
                            ELSE refeV.nombre END AS ReferenteNombre,
                       CASE WHEN r.TipoReferente = 'CLIENTE' THEN ISNULL(refeC.numeroIdentificacion, '')
                            ELSE ISNULL(refeV.cedula, '') END AS ReferenteIdentificacion,
                       r.TipoReferido,
                       COALESCE(r.ReferidoClienteId, ext.ClienteVinculadoId) AS ReferidoClienteRealId,
                       CASE WHEN r.TipoReferido = 'CLIENTE' THEN refdC.nombreRazonSocial
                            WHEN r.TipoReferido = 'ASESOR'  THEN refdV.nombre
                            ELSE ext.NombreCompleto END AS ReferidoNombre,
                       CASE WHEN r.TipoReferido = 'CLIENTE' THEN ISNULL(refdC.numeroIdentificacion, '')
                            WHEN r.TipoReferido = 'ASESOR'  THEN ISNULL(refdV.cedula, '')
                            ELSE ISNULL(ext.Identificacion, '') END AS ReferidoIdentificacion,
                       r.ReferidoExternoId,
                       CAST(NULL AS INT) AS ReferenteExternoId,
                       ext.Telefono AS ExternoTelefono,
                       ext.Correo AS ExternoCorreo,
                       ext.ClienteVinculadoId,
                       r.Parentesco, r.Observacion, r.Estado,
                       CAST(NULL AS DATE) AS FechaIngresoRelacion,
                       CAST(NULL AS DATE) AS FechaCaducidadRelacion,
                       'Sin fecha' AS EstadoVigencia,
                       r.FechaRegistro,
                       ISNULL(u.usu_nombre, 'Sistema') AS UsuarioNombre
                FROM dbo.GTReferidoRelacion r
                LEFT JOIN dbo.CLIENTES refeC ON refeC.codCliente = r.ReferenteClienteId
                LEFT JOIN dbo.VENDEDOR refeV ON refeV.sec = r.ReferenteVendedorId
                LEFT JOIN dbo.CLIENTES refdC ON refdC.codCliente = r.ReferidoClienteId
                LEFT JOIN dbo.VENDEDOR refdV ON refdV.sec = r.ReferidoVendedorId
                LEFT JOIN dbo.GTReferidoExterno ext ON ext.Id = r.ReferidoExternoId
                LEFT JOIN dbo.Usuario u ON u.usu_secuencial = r.UsuarioRegistroId
                WHERE (@clienteId IS NULL OR r.ClienteId = @clienteId OR r.ReferenteClienteId = @clienteId OR r.ReferidoClienteId = @clienteId OR ext.ClienteVinculadoId = @clienteId)
                  AND (@tipo = '' OR r.TipoReferente = @tipo OR r.TipoReferido = @tipo)
                ORDER BY r.Id DESC;";

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = (object)clienteId ?? DBNull.Value;
                cmd.Parameters.Add("@tipo", SqlDbType.VarChar, 20).Value = (tipoReferidoFiltro ?? string.Empty).Trim().ToUpperInvariant();
                using (var da = new SqlDataAdapter(cmd))
                {
                    da.Fill(dt);
                }
            }
            return dt;
        }

        /// <summary>
        /// Guarda o actualiza quien recomendo a un cliente (REFERENTE -> clienteReferidoId)
        /// desde Crear o Editar Cliente.
        /// - Si tipoReferente es vacio: desactiva la relacion activa (conservando historial y fechas).
        /// - Si el referente no cambio: NO duplica la relacion ni reinicia fechas.
        /// - Si el referente cambio (o no existia): conserva la relacion anterior como INACTIVO
        ///   y crea la nueva con FechaIngresoRelacion = Hoy y FechaCaducidadRelacion = Hoy + 365 dias.
        /// - Nunca inserta personas externas en dbo.CLIENTES.
        /// </summary>
        public static bool GuardarReferenteParaCliente(
            int clienteReferidoId,
            string tipoReferente,
            int? referenteClienteId,
            int? referenteVendedorId,
            int? referenteExternoId,
            string extNombre,
            string extIdentificacion,
            string extTelefono,
            string extCorreo,
            string extObservacion,
            string parentesco,
            int usuarioId,
            out string mensaje)
        {
            mensaje = string.Empty;
            if (!EstructuraDisponible())
            {
                mensaje = "Las tablas de referidos no están disponibles.";
                return false;
            }
            if (clienteReferidoId <= 0)
            {
                mensaje = "Guarde el cliente antes de registrar la relación de referido.";
                return false;
            }

            tipoReferente = (tipoReferente ?? string.Empty).Trim().ToUpperInvariant();
            if (tipoReferente == "NINGUNO") tipoReferente = string.Empty;

            if (!string.IsNullOrEmpty(tipoReferente)
                && tipoReferente != TipoCliente
                && tipoReferente != TipoAsesor
                && tipoReferente != TipoExterno)
            {
                mensaje = "Tipo de referido inválido.";
                return false;
            }

            if (tipoReferente == TipoCliente)
            {
                if (!referenteClienteId.HasValue || referenteClienteId.Value <= 0)
                {
                    // Referido opcional: no crea relacion incompleta
                    mensaje = "Sin referente seleccionado; no se creó relación.";
                    return true;
                }
                if (referenteClienteId.Value == clienteReferidoId)
                {
                    mensaje = "No se permite la autorreferencia (un cliente no puede ser su propio referido).";
                    return false;
                }
            }
            else if (tipoReferente == TipoAsesor)
            {
                if (!referenteVendedorId.HasValue || referenteVendedorId.Value <= 0)
                {
                    mensaje = "Sin asesor seleccionado; no se creó relación.";
                    return true;
                }
            }
            else if (tipoReferente == TipoExterno)
            {
                bool tieneExtId = referenteExternoId.HasValue && referenteExternoId.Value > 0;
                if (!tieneExtId && string.IsNullOrWhiteSpace(extNombre))
                {
                    mensaje = "El nombre completo de la nueva persona externa es obligatorio.";
                    return false;
                }
                if (!TieneColumnasReferenteExternoEHistorial())
                {
                    mensaje = "Falta ejecutar el script db/20261224_005_referente_externo_e_historial.sql para soportar personas externas como referentes.";
                    return false;
                }
            }

            bool extHist = TieneColumnasReferenteExternoEHistorial();
            DateTime hoy = DateTime.Today;
            DateTime caducidad = hoy.AddDays(DiasVigenciaRelacion);
            object usrParam = usuarioId > 0 ? (object)usuarioId : DBNull.Value;
            string parClean = string.IsNullOrWhiteSpace(parentesco) ? null : parentesco.Trim();

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    // Consultar relacion activa actual donde este cliente es el REFERIDO
                    int? relActualId = null;
                    string relActualTipo = string.Empty;
                    int? relActualCli = null;
                    int? relActualVend = null;
                    int? relActualExt = null;
                    string relActualPar = null;

                    string sqlAct = extHist ? @"
                        SELECT TOP 1 Id, TipoReferente, ReferenteClienteId, ReferenteVendedorId, ReferenteExternoId, Parentesco
                        FROM dbo.GTReferidoRelacion WITH (UPDLOCK, HOLDLOCK)
                        WHERE TipoReferido = 'CLIENTE' AND ReferidoClienteId = @cli AND Estado IN ('ACTIVO', 'VINCULADO')
                        ORDER BY Id DESC;" : @"
                        SELECT TOP 1 Id, TipoReferente, ReferenteClienteId, ReferenteVendedorId, CAST(NULL AS INT) AS ReferenteExternoId, Parentesco
                        FROM dbo.GTReferidoRelacion WITH (UPDLOCK, HOLDLOCK)
                        WHERE TipoReferido = 'CLIENTE' AND ReferidoClienteId = @cli AND Estado IN ('ACTIVO', 'VINCULADO')
                        ORDER BY Id DESC;";

                    using (var cmdAct = new SqlCommand(sqlAct, cn, tx))
                    {
                        cmdAct.Parameters.Add("@cli", SqlDbType.Int).Value = clienteReferidoId;
                        using (var rd = cmdAct.ExecuteReader())
                        {
                            if (rd.Read())
                            {
                                relActualId = Convert.ToInt32(rd["Id"]);
                                relActualTipo = Convert.ToString(rd["TipoReferente"] ?? string.Empty).Trim().ToUpperInvariant();
                                relActualCli = rd["ReferenteClienteId"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["ReferenteClienteId"]);
                                relActualVend = rd["ReferenteVendedorId"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["ReferenteVendedorId"]);
                                relActualExt = rd["ReferenteExternoId"] == DBNull.Value ? (int?)null : Convert.ToInt32(rd["ReferenteExternoId"]);
                                relActualPar = rd["Parentesco"] == DBNull.Value ? null : Convert.ToString(rd["Parentesco"]).Trim();
                            }
                        }
                    }

                    // Caso 1: Sin referente (quitar) -> desactivar relacion previa conservando historial y fechas
                    if (string.IsNullOrEmpty(tipoReferente))
                    {
                        if (relActualId.HasValue)
                        {
                            using (var cmdInac = new SqlCommand(
                                "UPDATE dbo.GTReferidoRelacion SET Estado = 'INACTIVO' WHERE Id = @id;", cn, tx))
                            {
                                cmdInac.Parameters.Add("@id", SqlDbType.Int).Value = relActualId.Value;
                                cmdInac.ExecuteNonQuery();
                            }
                            tx.Commit();
                            mensaje = "Se retiró el referente actual conservando el historial anterior.";
                            return true;
                        }
                        tx.Commit();
                        mensaje = "Sin cambios de referido.";
                        return true;
                    }

                    // Resolver persona externa si es nueva o ya existente
                    int? extIdFinal = referenteExternoId;
                    if (tipoReferente == TipoExterno && (!extIdFinal.HasValue || extIdFinal.Value <= 0))
                    {
                        string idNorm = (extIdentificacion ?? string.Empty).Trim();
                        if (!string.IsNullOrEmpty(idNorm))
                        {
                            using (var cmdDupExt = new SqlCommand(
                                "SELECT Id FROM dbo.GTReferidoExterno WITH (UPDLOCK, HOLDLOCK) WHERE LTRIM(RTRIM(Identificacion)) = @id;", cn, tx))
                            {
                                cmdDupExt.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = idNorm;
                                object existente = cmdDupExt.ExecuteScalar();
                                if (existente != null && existente != DBNull.Value)
                                {
                                    extIdFinal = Convert.ToInt32(existente);
                                }
                            }
                        }

                        if (!extIdFinal.HasValue || extIdFinal.Value <= 0)
                        {
                            using (var cmdExt = new SqlCommand(@"
                                INSERT INTO dbo.GTReferidoExterno (NombreCompleto, Identificacion, Telefono, Correo, Parentesco, Observacion, Estado, UsuarioRegistroId)
                                OUTPUT INSERTED.Id
                                VALUES (@nom, @id, @tel, @cor, @par, @obs, 'ACTIVO', @usr);", cn, tx))
                            {
                                cmdExt.Parameters.Add("@nom", SqlDbType.VarChar, 200).Value = extNombre.Trim().ToUpperInvariant();
                                cmdExt.Parameters.Add("@id", SqlDbType.VarChar, 20).Value = string.IsNullOrEmpty(idNorm) ? (object)DBNull.Value : idNorm;
                                cmdExt.Parameters.Add("@tel", SqlDbType.VarChar, 50).Value = string.IsNullOrWhiteSpace(extTelefono) ? (object)DBNull.Value : extTelefono.Trim();
                                cmdExt.Parameters.Add("@cor", SqlDbType.VarChar, 150).Value = string.IsNullOrWhiteSpace(extCorreo) ? (object)DBNull.Value : extCorreo.Trim();
                                cmdExt.Parameters.Add("@par", SqlDbType.VarChar, 60).Value = (object)parClean ?? DBNull.Value;
                                cmdExt.Parameters.Add("@obs", SqlDbType.VarChar, 500).Value = string.IsNullOrWhiteSpace(extObservacion) ? (object)DBNull.Value : extObservacion.Trim();
                                cmdExt.Parameters.Add("@usr", SqlDbType.Int).Value = usrParam;
                                extIdFinal = Convert.ToInt32(cmdExt.ExecuteScalar());
                            }
                        }
                    }

                    // Verificar si es exactamente el mismo referente -> NO duplicar ni reiniciar fechas
                    bool mismoReferente = relActualId.HasValue && relActualTipo == tipoReferente && (
                        (tipoReferente == TipoCliente && relActualCli == referenteClienteId) ||
                        (tipoReferente == TipoAsesor && relActualVend == referenteVendedorId) ||
                        (tipoReferente == TipoExterno && relActualExt == extIdFinal)
                    );

                    if (mismoReferente)
                    {
                        if (!string.Equals(relActualPar ?? string.Empty, parClean ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                        {
                            using (var cmdPar = new SqlCommand(
                                "UPDATE dbo.GTReferidoRelacion SET Parentesco = @par WHERE Id = @id;", cn, tx))
                            {
                                cmdPar.Parameters.Add("@par", SqlDbType.VarChar, 60).Value = (object)parClean ?? DBNull.Value;
                                cmdPar.Parameters.Add("@id", SqlDbType.Int).Value = relActualId.Value;
                                cmdPar.ExecuteNonQuery();
                            }
                        }
                        tx.Commit();
                        mensaje = "Relación de referido sin cambios (se conservaron las fechas originales).";
                        return true;
                    }

                    // Desactivar relacion anterior conservando su historial y fechas
                    if (relActualId.HasValue)
                    {
                        using (var cmdInac = new SqlCommand(
                            "UPDATE dbo.GTReferidoRelacion SET Estado = 'INACTIVO' WHERE Id = @id;", cn, tx))
                        {
                            cmdInac.Parameters.Add("@id", SqlDbType.Int).Value = relActualId.Value;
                            cmdInac.ExecuteNonQuery();
                        }
                    }

                    // Insertar nueva relacion con fechas automaticas en servidor (+365 dias)
                    string sqlIns = extHist ? @"
                        INSERT INTO dbo.GTReferidoRelacion (
                            ClienteId, TipoReferente, ReferenteClienteId, ReferenteVendedorId, ReferenteExternoId,
                            TipoReferido, ReferidoClienteId, ReferidoVendedorId, ReferidoExternoId,
                            Parentesco, Observacion, Estado, UsuarioRegistroId,
                            FechaIngresoRelacion, FechaCaducidadRelacion
                        ) VALUES (
                            @cli, @tipoRefe, @refeCli, @refeVend, @refeExt,
                            'CLIENTE', @cli, NULL, NULL,
                            @par, @obs, 'ACTIVO', @usr,
                            @fIng, @fCad
                        );" : @"
                        INSERT INTO dbo.GTReferidoRelacion (
                            ClienteId, TipoReferente, ReferenteClienteId, ReferenteVendedorId,
                            TipoReferido, ReferidoClienteId, ReferidoVendedorId, ReferidoExternoId,
                            Parentesco, Observacion, Estado, UsuarioRegistroId
                        ) VALUES (
                            @cli, @tipoRefe, @refeCli, @refeVend,
                            'CLIENTE', @cli, NULL, NULL,
                            @par, @obs, 'ACTIVO', @usr
                        );";

                    using (var cmdIns = new SqlCommand(sqlIns, cn, tx))
                    {
                        cmdIns.Parameters.Add("@cli", SqlDbType.Int).Value = clienteReferidoId;
                        cmdIns.Parameters.Add("@tipoRefe", SqlDbType.VarChar, 20).Value = tipoReferente;
                        cmdIns.Parameters.Add("@refeCli", SqlDbType.Int).Value = (object)(tipoReferente == TipoCliente ? referenteClienteId : null) ?? DBNull.Value;
                        cmdIns.Parameters.Add("@refeVend", SqlDbType.Int).Value = (object)(tipoReferente == TipoAsesor ? referenteVendedorId : null) ?? DBNull.Value;
                        if (extHist)
                        {
                            cmdIns.Parameters.Add("@refeExt", SqlDbType.Int).Value = (object)(tipoReferente == TipoExterno ? extIdFinal : null) ?? DBNull.Value;
                            cmdIns.Parameters.Add("@fIng", SqlDbType.Date).Value = hoy;
                            cmdIns.Parameters.Add("@fCad", SqlDbType.Date).Value = caducidad;
                        }
                        cmdIns.Parameters.Add("@par", SqlDbType.VarChar, 60).Value = (object)parClean ?? DBNull.Value;
                        cmdIns.Parameters.Add("@obs", SqlDbType.VarChar, 500).Value = string.IsNullOrWhiteSpace(extObservacion) ? (object)DBNull.Value : extObservacion.Trim();
                        cmdIns.Parameters.Add("@usr", SqlDbType.Int).Value = usrParam;
                        cmdIns.ExecuteNonQuery();
                    }

                    // Sincronizar fechas heredadas en CLIENTES solo cuando se crea una relacion nueva
                    using (var cmdSync = new SqlCommand(@"
                        UPDATE dbo.CLIENTES
                        SET fechaIngresoReferido = @fIng,
                            fechaCaducidadReferido = @fCad
                        WHERE codCliente = @cli;", cn, tx))
                    {
                        cmdSync.Parameters.Add("@fIng", SqlDbType.Date).Value = hoy;
                        cmdSync.Parameters.Add("@fCad", SqlDbType.Date).Value = caducidad;
                        cmdSync.Parameters.Add("@cli", SqlDbType.Int).Value = clienteReferidoId;
                        cmdSync.ExecuteNonQuery();
                    }

                    tx.Commit();
                    mensaje = string.Format("Relación de referido guardada (vigencia: {0:dd/MM/yyyy} a {1:dd/MM/yyyy}).", hoy, caducidad);
                    return true;
                }
            }
        }

        /// <summary>
        /// Vincula un referido externo existente con su nuevo codCliente cuando luego se registra en el CRM,
        /// conservando la trazabilidad original de la recomendacion.
        /// </summary>
        public static bool VincularExternoACliente(int referidoExternoId, int codClienteNuevo, int usuarioId, out string mensaje)
        {
            mensaje = string.Empty;
            if (!EstructuraDisponible()) { mensaje = "Estructura SQL no disponible."; return false; }
            if (usuarioId <= 0) { mensaje = "Se requiere una sesión de usuario válida."; return false; }
            if (referidoExternoId <= 0 || codClienteNuevo <= 0) { mensaje = "Seleccione el referido externo y el cliente a vincular."; return false; }

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    using (var cmdCheck = new SqlCommand(@"
                        SELECT e.ClienteVinculadoId, r.ReferenteClienteId
                        FROM dbo.GTReferidoExterno e WITH (UPDLOCK, HOLDLOCK)
                        LEFT JOIN dbo.GTReferidoRelacion r ON r.ReferidoExternoId = e.Id
                        WHERE e.Id = @extId;", cn, tx))
                    {
                        cmdCheck.Parameters.Add("@extId", SqlDbType.Int).Value = referidoExternoId;
                        using (var rd = cmdCheck.ExecuteReader())
                        {
                            if (!rd.Read()) { mensaje = "Referido externo no encontrado."; return false; }
                            if (rd["ClienteVinculadoId"] != DBNull.Value)
                            {
                                mensaje = "Este referido externo ya fue vinculado previamente a un cliente.";
                                return false;
                            }
                            if (rd["ReferenteClienteId"] != DBNull.Value && Convert.ToInt32(rd["ReferenteClienteId"]) == codClienteNuevo)
                            {
                                mensaje = "No se puede vincular al mismo cliente que realizó la recomendación (autorreferencia).";
                                return false;
                            }
                        }
                    }

                    using (var cmdUpdExt = new SqlCommand(@"
                        UPDATE dbo.GTReferidoExterno
                        SET ClienteVinculadoId = @cli, FechaVinculacion = GETDATE(), Estado = 'VINCULADO', UsuarioVinculacionId = @usr
                        WHERE Id = @extId;", cn, tx))
                    {
                        cmdUpdExt.Parameters.Add("@cli", SqlDbType.Int).Value = codClienteNuevo;
                        cmdUpdExt.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
                        cmdUpdExt.Parameters.Add("@extId", SqlDbType.Int).Value = referidoExternoId;
                        cmdUpdExt.ExecuteNonQuery();
                    }

                    using (var cmdUpdRel = new SqlCommand(@"
                        UPDATE dbo.GTReferidoRelacion
                        SET Estado = 'VINCULADO'
                        WHERE ReferidoExternoId = @extId AND Estado = 'ACTIVO';", cn, tx))
                    {
                        cmdUpdRel.Parameters.Add("@extId", SqlDbType.Int).Value = referidoExternoId;
                        cmdUpdRel.ExecuteNonQuery();
                    }

                    tx.Commit();
                    mensaje = "Referido externo vinculado correctamente al cliente #" + codClienteNuevo + ", conservando el historial original.";
                    return true;
                }
            }
        }
    }
}
