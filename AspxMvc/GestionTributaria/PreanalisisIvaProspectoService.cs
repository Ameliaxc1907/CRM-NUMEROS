using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Security;

namespace AspxMvc.GestionTributaria
{
    internal sealed class PreanalisisIvaProspectoService
    {
        private const int MaxBytesEnvio = 8 * 1024 * 1024;
        private const int MaxAdjuntos = 30;
        private const int MaxLongitudCredencialSri = 50;
        private const string PropositoSri = "AspxMvc.PreanalisisIvaProspecto.Sri";
        private readonly int usuarioId;
        private readonly int perfil;

        internal PreanalisisIvaProspectoService(int usuarioId)
        {
            this.usuarioId = usuarioId;
            using (var cn = Abrir())
            using (var cmd = new SqlCommand("SELECT tipoUsuario FROM dbo.Usuario WHERE usu_secuencial=@usuario AND usu_estado='A'", cn))
            {
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                int.TryParse(Convert.ToString(cmd.ExecuteScalar()), out perfil);
            }
        }

        internal static bool EsPerfilSolicitante(int tipo) { return tipo == 1 || tipo == 2 || tipo == 3; }
        internal bool PuedeSolicitar { get { return EsPerfilSolicitante(perfil); } }
        internal bool EsCoordinador { get { return perfil == 4; } }
        internal bool EsAnalista { get { return perfil == 10 || EsCoordinador; } }

        internal bool PuedeAsignar(string estado)
        {
            return EsCoordinador && (estado == "PENDIENTE" || estado == "ASIGNADO");
        }

        internal bool PuedeVerAnalisisRenta(string modulo)
        {
            return (EsAnalista || perfil == 1) && OrdenesDevolucionesGestionService.EsModuloAnalisis(modulo);
        }

        internal static bool ConexionSeguraSri(HttpRequest request)
        {
            return request.IsSecureConnection || (request.IsLocal && request.Url.IsLoopback);
        }

        private const string ProspectoDisponible = @"
            SELECT p.Id, CAST('' AS nvarchar(30)) AS ruc, p.NombreCompleto AS nombre,
                o.Id AS OportunidadId, o.ServicioPrincipalId
            FROM dbo.ComercialClientePotencial p
            CROSS APPLY (
                SELECT TOP (1) op.Id,op.ServicioPrincipalId
                FROM dbo.ComercialOportunidad op
                WHERE op.ClientePotencialId=p.Id AND op.ClienteId IS NULL AND op.Estado='ACTIVA'
                  AND (@perfil=1 OR op.ResponsableUsuarioId=@usuario)
                  AND (@oportunidad=0 OR op.Id=@oportunidad)
                ORDER BY op.Id DESC
            ) o
            WHERE @potencial=1 AND p.Id=@id
            UNION ALL
            SELECT idClienteSuperintendencia,ruc,nombre,NULL,0 FROM dbo.GTSUPERINTENDENCIACLIENTES
            WHERE @potencial=0 AND @oportunidad=0 AND idClienteSuperintendencia=@id";

        private const string DesdeSolicitud = @" FROM dbo.PreanalisisIvaProspecto s
            LEFT JOIN dbo.GTSUPERINTENDENCIACLIENTES p ON s.EsClientePotencial=0 AND p.idClienteSuperintendencia=s.ProspectoId
            LEFT JOIN dbo.ComercialClientePotencial c ON s.EsClientePotencial=1 AND c.Id=s.ProspectoId ";

        private const string IdentidadProspecto = "p.ruc,COALESCE(p.nombre,c.NombreCompleto) AS nombre";

        internal DataTable ObtenerProspecto(int prospectoId, bool potencial, int oportunidadId)
        {
            ExigirComercial();
            return Consultar(@"SELECT TOP (2) p.ruc,p.nombre,p.ServicioPrincipalId,s.Id
                FROM (" + ProspectoDisponible + @") p
                LEFT JOIN dbo.PreanalisisIvaProspecto s ON s.ProspectoId=p.Id AND s.EsClientePotencial=@potencial
                AND (@oportunidad=0 OR s.OportunidadId=@oportunidad)
                AND (@perfil=1 OR s.VendedorId=@usuario) ORDER BY s.Id", prospectoId, potencial, oportunidadId: oportunidadId);
        }

        private const string SolicitudConOrigen = @"(s.EsClientePotencial=0 OR EXISTS
            (SELECT 1 FROM dbo.ComercialOportunidad o WHERE o.ClientePotencialId=s.ProspectoId
             AND (s.OportunidadId IS NULL OR o.Id=s.OportunidadId)))";

        private const string BloqueoProspectoPotencial = @"IF @potencial=1
            BEGIN
                DECLARE @prospectoBloqueado int;
                SELECT @prospectoBloqueado=Id FROM dbo.ComercialClientePotencial WITH (UPDLOCK,HOLDLOCK) WHERE Id=@id;
            END; ";

        private const string AccesoSolicitud = @"((@perfil IN (2,3) AND s.VendedorId=@usuario)
            OR @perfil IN (1,4) OR (@perfil=10 AND s.AnalistaId=@usuario)) AND " + SolicitudConOrigen;

        internal static void EliminarSolicitudesSinOportunidad(SqlConnection cn, SqlTransaction tx, int prospectoId)
        {
            using (var cmd = new SqlCommand(@"IF OBJECT_ID(N'dbo.PreanalisisIvaProspecto',N'U') IS NOT NULL
                AND NOT EXISTS (SELECT 1 FROM dbo.ComercialOportunidad WITH (HOLDLOCK) WHERE ClientePotencialId=@prospecto)
                BEGIN
                    DECLARE @solicitudes TABLE (Id int PRIMARY KEY);
                    INSERT @solicitudes (Id)
                    SELECT Id FROM dbo.PreanalisisIvaProspecto WITH (UPDLOCK,HOLDLOCK)
                    WHERE EsClientePotencial=1 AND ProspectoId=@prospecto AND OportunidadId IS NULL;

                    DELETE a FROM dbo.PreanalisisIvaProspectoAdjunto a INNER JOIN @solicitudes ids ON ids.Id=a.SolicitudId;
                    DELETE s FROM dbo.PreanalisisIvaProspecto s INNER JOIN @solicitudes ids ON ids.Id=s.Id;
                END", cn, tx))
            {
                cmd.Parameters.Add("@prospecto", SqlDbType.Int).Value = prospectoId;
                cmd.ExecuteNonQuery();
            }
        }

        private const string AvisoPropio = "CONVERT(bit,CASE WHEN s.VendedorId=@usuario THEN s.ResultadoPendienteLectura ELSE 0 END) AS ResultadoPendienteLectura";

        internal DataTable ObtenerSolicitud(int id)
        {
            return Consultar(@"SELECT s.Id,s.ProspectoId,s.EsClientePotencial,s.TipoProspecto,s.Estado,s.VendedorId,s.AnalistaId,s.VersionFila,s.Valor,
                s.OportunidadId,o.ValorEstimado,o.Moneda,c.Telefono,c.Correo,
                s.PeriodoInicial,s.PeriodoFinal,s.Observaciones," + AvisoPropio + @",
                COALESCE(s.ServicioPrincipalId,(SELECT TOP (1) o.ServicioPrincipalId FROM dbo.ComercialOportunidad o
                        WHERE s.EsClientePotencial=1 AND o.ClientePotencialId=s.ProspectoId AND o.Estado='ACTIVA' ORDER BY o.Id DESC), 0) AS ServicioPrincipalId,
                u.usu_nombre AS Analista,
                CONVERT(bit,CASE WHEN s.AccesoSri IS NULL THEN 0 ELSE 1 END) AS TieneSri," + IdentidadProspecto
                + DesdeSolicitud + @" LEFT JOIN dbo.Usuario u ON u.usu_secuencial=s.AnalistaId
                LEFT JOIN dbo.ComercialOportunidad o ON o.Id=s.OportunidadId
                WHERE s.Id=@id AND " + AccesoSolicitud, id);
        }

        internal DataTable ListarAdjuntos(int id)
        {
            return Consultar(@"SELECT a.Id,a.Nombre,a.Declaracion FROM dbo.PreanalisisIvaProspectoAdjunto a
                INNER JOIN dbo.PreanalisisIvaProspecto s ON s.Id=a.SolicitudId
                WHERE a.SolicitudId=@id AND " + AccesoSolicitud + " ORDER BY a.Declaracion DESC,a.Id", id);
        }

        internal DataTable ListarSolicitudes(int pagina, int prospectoId = 0, bool potencial = false, int oportunidadId = 0)
        {
            return Consultar(@"SELECT s.Id,s.TipoProspecto,s.Estado,s.OportunidadId,
                u.usu_nombre AS Analista,v.usu_nombre AS Solicitante," + AvisoPropio + "," + IdentidadProspecto + DesdeSolicitud
                + @" LEFT JOIN dbo.Usuario u ON u.usu_secuencial=s.AnalistaId
                LEFT JOIN dbo.Usuario v ON v.usu_secuencial=s.VendedorId
                WHERE " + AccesoSolicitud + @"
                AND (@prospecto=0 OR (s.ProspectoId=@prospecto AND s.EsClientePotencial=@potencial))
                AND (@oportunidad=0 OR s.OportunidadId=@oportunidad)
                ORDER BY CASE WHEN @perfil IN (1,4) AND s.Estado='PENDIENTE' THEN 0
                              WHEN @perfil IN (2,3) AND s.ResultadoPendienteLectura=1 THEN 0 ELSE 1 END,
                    s.FechaActualizacion DESC,s.Id DESC
                OFFSET @id ROWS FETCH NEXT 26 ROWS ONLY", pagina * 25, potencial, prospectoId, oportunidadId);
        }

        internal DataTable ListarAnalistas()
        {
            ExigirAsignacion();
            return Consultar(@"SELECT usu_secuencial, usu_nombre FROM dbo.Usuario
                WHERE usu_estado='A' AND tipoUsuario IN (4,10) ORDER BY usu_nombre,usu_secuencial", 0);
        }

        internal void Asignar(int solicitudId, int analistaId, byte[] version)
        {
            ExigirAsignacion();
            using (var cn = Abrir())
            using (var cmd = new SqlCommand(@"UPDATE s SET Estado='ASIGNADO',CoordinadorId=@usuario,AnalistaId=@analista,
                FechaActualizacion=SYSUTCDATETIME()
                FROM dbo.PreanalisisIvaProspecto s
                WHERE s.Id=@id AND s.Estado IN ('PENDIENTE','ASIGNADO') AND s.VersionFila=@version
                AND EXISTS (SELECT 1 FROM dbo.Usuario WHERE usu_secuencial=@usuario AND usu_estado='A' AND tipoUsuario=4)
                AND EXISTS (SELECT 1 FROM dbo.Usuario WHERE usu_secuencial=@analista AND usu_estado='A' AND tipoUsuario IN (4,10))
                AND " + SolicitudConOrigen, cn))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                cmd.Parameters.Add("@analista", SqlDbType.Int).Value = analistaId;
                AgregarVersion(cmd, version);
                ExigirCambio(cmd);
            }
        }

        private void ExigirAsignacion()
        {
            if (!EsCoordinador) throw new HttpException(403, "Acceso reservado al coordinador de Análisis.");
        }

        internal void ConsultarAccesoSri(int id, out string usuario, out string clave)
        {
            if (!EsAnalista) throw new HttpException(403, "Acceso reservado a Análisis.");
            var resultado = Consultar(@"SELECT AccesoSri,ProspectoId,EsClientePotencial,VendedorId FROM dbo.PreanalisisIvaProspecto s
                WHERE Id=@id AND AnalistaId=@usuario AND Estado='ASIGNADO' AND AccesoSri IS NOT NULL AND " + SolicitudConOrigen, id);
            if (resultado.Rows.Count != 1)
                throw new InvalidOperationException("El acceso al SRI no está disponible para esta solicitud.");

            DataRow fila = resultado.Rows[0];
            string[] datos = DescifrarAccesoSri((byte[])fila["AccesoSri"], (int)fila["ProspectoId"],
                (bool)fila["EsClientePotencial"], (int)fila["VendedorId"]).Split(new[] { '\n' }, 2);
            usuario = datos[0];
            clave = datos[1];
        }

        private static string DescifrarAccesoSri(byte[] cifrado, int prospectoId, bool potencial, int vendedorId)
        {
            try
            {
                byte[] datos = MachineKey.Unprotect(cifrado, ContextoSri(prospectoId, potencial, vendedorId));
                if (datos != null) return Encoding.UTF8.GetString(datos);
            }
            catch (CryptographicException ex)
            {
                throw new InvalidOperationException("No se pudo recuperar el acceso. Solicite que Comercial vuelva a proporcionarlo.", ex);
            }
            throw new InvalidOperationException("No se pudo recuperar el acceso. Solicite que Comercial vuelva a proporcionarlo.");
        }

        internal sealed class PreanalisisContinuacionDto
        {
            internal int SolicitudId;
            internal bool EsClientePotencial;
            internal string TipoProspecto;
            internal string Ruc;
            internal string Nombre;
            internal string Correo;
            internal string Telefono;
            internal int OportunidadId;
            internal int ServicioPrincipalId;
            internal bool EsServicioDevolucion;
            internal int ClienteId;
            internal bool ClienteFormal;
            internal bool ClienteCompleto;
            internal decimal? Valor;
            internal DateTime? PeriodoInicial;
            internal DateTime? PeriodoFinal;
        }

        private const string SqlClienteFormal = @"
            CASE WHEN c.codCliente IS NOT NULL
                      AND NULLIF(LTRIM(RTRIM(c.numeroIdentificacion)),'') IS NOT NULL
                      AND NULLIF(LTRIM(RTRIM(c.nombreRazonSocial)),'') IS NOT NULL
                 THEN 1 ELSE 0 END";

        private const string SqlClienteCompleto = @"
            CASE WHEN c.codCliente IS NOT NULL
                      AND NULLIF(LTRIM(RTRIM(c.nombreRazonSocial)),'') IS NOT NULL
                      AND NULLIF(LTRIM(RTRIM(c.numeroIdentificacion)),'') IS NOT NULL
                      AND NULLIF(LTRIM(RTRIM(c.tipoIdentificacion)),'') IS NOT NULL
                      AND NULLIF(LTRIM(RTRIM(c.celular)),'') IS NOT NULL
                      AND c.fechaIngreso IS NOT NULL AND NULLIF(LTRIM(RTRIM(c.canal)),'') IS NOT NULL
                      AND NULLIF(LTRIM(RTRIM(c.grupo)),'') IS NOT NULL AND ISNULL(c.idVendedor,0)>0
                      AND ISNULL(c.origen,0)>0 AND ISNULL(c.idEjecutivoCuenta,0)>0 AND ISNULL(c.regimen,0)>0
                      AND NULLIF(LTRIM(RTRIM(c.actividadEconomica)),'') IS NOT NULL
                      AND ((c.tipo_cliente='1' AND NULLIF(LTRIM(RTRIM(c.nombre1)),'') IS NOT NULL
                            AND NULLIF(LTRIM(RTRIM(c.apellidoPaterno)),'') IS NOT NULL
                            AND c.fechaNacimiento IS NOT NULL AND LEN(LTRIM(RTRIM(ISNULL(c.direccion,''))))>=10)
                           OR (c.tipo_cliente='2')) THEN 1 ELSE 0 END";

        internal PreanalisisContinuacionDto ObtenerDatosContinuacion(int solicitudId)
        {
            if (!PuedeSolicitar || solicitudId <= 0)
                return null;

            DataTable tabla = Consultar(@"
                SELECT TOP (1)
                    s.Id, s.EsClientePotencial, s.TipoProspecto, s.Valor, s.PeriodoInicial, s.PeriodoFinal,
                    COALESCE(p.ruc, cliExist.numeroIdentificacion, '') AS Ruc,
                    COALESCE(p.nombre, cp.NombreCompleto, '') AS Nombre,
                    COALESCE(cp.Correo, '') AS Correo,
                    COALESCE(cp.Telefono, '') AS Telefono,
                    ISNULL(op.Id, 0) AS OportunidadId,
                    COALESCE(s.ServicioPrincipalId, op.ServicioPrincipalId, 0) AS ServicioPrincipalId,
                    COALESCE(op.ClienteId, cliExist.codCliente, 0) AS ClienteId,
                    " + SqlClienteFormal + @" AS ClienteFormal,
                    " + SqlClienteCompleto + @" AS ClienteCompleto
                FROM dbo.PreanalisisIvaProspecto s
                LEFT JOIN dbo.GTSUPERINTENDENCIACLIENTES p
                    ON s.EsClientePotencial=0 AND p.idClienteSuperintendencia=s.ProspectoId
                LEFT JOIN dbo.ComercialClientePotencial cp
                    ON s.EsClientePotencial=1 AND cp.Id=s.ProspectoId
                OUTER APPLY (
                    SELECT TOP (1) o.Id, o.ClienteId, o.ServicioPrincipalId
                    FROM dbo.ComercialOportunidad o
                    WHERE s.EsClientePotencial=1 AND o.ClientePotencialId=s.ProspectoId AND o.Estado='ACTIVA'
                      AND (s.OportunidadId IS NULL OR o.Id=s.OportunidadId)
                    ORDER BY CASE WHEN o.ResponsableUsuarioId=s.VendedorId THEN 0 ELSE 1 END, o.Id DESC
                ) op
                OUTER APPLY (
                    SELECT TOP (1) c0.*
                    FROM dbo.CLIENTES c0
                    WHERE c0.codCliente = op.ClienteId
                       OR (s.EsClientePotencial=0 AND NULLIF(LTRIM(RTRIM(p.ruc)),'') IS NOT NULL
                           AND LTRIM(RTRIM(c0.numeroIdentificacion)) = LTRIM(RTRIM(p.ruc)))
                    ORDER BY CASE WHEN c0.codCliente = op.ClienteId THEN 0 ELSE 1 END, c0.codCliente DESC
                ) cliExist
                LEFT JOIN dbo.CLIENTES c ON c.codCliente = COALESCE(op.ClienteId, cliExist.codCliente)
                WHERE s.Id=@id AND s.Estado='FAVORABLE' AND " + AccesoSolicitud, solicitudId);

            if (tabla.Rows.Count == 0)
                return null;

            DataRow row = tabla.Rows[0];
            int servicioPrincipalId = Convert.ToInt32(row["ServicioPrincipalId"]);
            return new PreanalisisContinuacionDto
            {
                SolicitudId = Convert.ToInt32(row["Id"]),
                EsClientePotencial = Convert.ToBoolean(row["EsClientePotencial"]),
                TipoProspecto = Convert.ToString(row["TipoProspecto"]),
                Ruc = Convert.ToString(row["Ruc"]).Trim(),
                Nombre = Convert.ToString(row["Nombre"]).Trim(),
                Correo = Convert.ToString(row["Correo"]).Trim(),
                Telefono = Convert.ToString(row["Telefono"]).Trim(),
                OportunidadId = Convert.ToInt32(row["OportunidadId"]),
                ServicioPrincipalId = servicioPrincipalId,
                EsServicioDevolucion = OrdenesDevolucionesService.EsServicioDevolucionId(servicioPrincipalId),
                ClienteId = Convert.ToInt32(row["ClienteId"]),
                ClienteFormal = Convert.ToInt32(row["ClienteFormal"]) == 1,
                ClienteCompleto = Convert.ToInt32(row["ClienteCompleto"]) == 1,
                Valor = row["Valor"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(row["Valor"]),
                PeriodoInicial = row["PeriodoInicial"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(row["PeriodoInicial"]),
                PeriodoFinal = row["PeriodoFinal"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(row["PeriodoFinal"])
            };
        }

        internal bool ObtenerAccesoSriParaConversion(int solicitudId, out string usuarioSri, out string claveSri)
        {
            usuarioSri = string.Empty;
            claveSri = string.Empty;
            if (!PuedeSolicitar || solicitudId <= 0)
                return false;

            DataTable tabla = Consultar(@"
                SELECT TOP (1) s.ProspectoId, s.EsClientePotencial, s.VendedorId, s.AccesoSri
                FROM dbo.PreanalisisIvaProspecto s
                WHERE s.Id=@id
                  AND s.AccesoSri IS NOT NULL
                  AND s.Estado IN ('FAVORABLE','SIN_CREDITO')
                  AND " + AccesoSolicitud + @"
                  AND (@perfil=1 OR s.VendedorId=@usuario OR EXISTS (
                      SELECT 1 FROM dbo.ComercialOportunidad o
                      WHERE s.EsClientePotencial=1
                        AND o.ClientePotencialId=s.ProspectoId
                        AND o.Estado='ACTIVA'
                        AND o.ResponsableUsuarioId=@usuario))",
                solicitudId);

            if (tabla.Rows.Count == 0)
                return false;

            DataRow fila = tabla.Rows[0];
            try
            {
                string plano = DescifrarAccesoSri((byte[])fila["AccesoSri"], (int)fila["ProspectoId"],
                    (bool)fila["EsClientePotencial"], (int)fila["VendedorId"]);
                string[] partes = (plano ?? string.Empty).Split(new[] { '\n' }, 2);
                usuarioSri = partes.Length > 0 ? (partes[0] ?? string.Empty).Trim() : string.Empty;
                claveSri = partes.Length > 1 ? (partes[1] ?? string.Empty).Trim() : string.Empty;
                return !string.IsNullOrEmpty(usuarioSri) || !string.IsNullOrEmpty(claveSri);
            }
            catch (InvalidOperationException)
            {
                usuarioSri = string.Empty;
                claveSri = string.Empty;
                return false;
            }
        }

        internal int PrepararOportunidadParaConversion(int solicitudId, int clienteIdExistente = 0)
        {
            ExigirComercial();
            PreanalisisContinuacionDto datos = ObtenerDatosContinuacion(solicitudId);
            if (datos == null)
                throw new InvalidOperationException("El preanálisis no está disponible o no tiene resultado favorable.");
            if (datos.OportunidadId <= 0)
                return 0;

            using (var cn = Abrir())
            using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
            {
                string etapaActual = null;
                int clienteActual = 0;
                using (var cmd = new SqlCommand(@"
                    SELECT Etapa, ISNULL(ClienteId, 0) FROM dbo.ComercialOportunidad WITH (UPDLOCK,ROWLOCK)
                    WHERE Id=@id AND Estado='ACTIVA'", cn, tx))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = datos.OportunidadId;
                    using (var lector = cmd.ExecuteReader())
                    {
                        if (!lector.Read())
                            throw new InvalidOperationException("La oportunidad asociada ya no está activa.");
                        etapaActual = Convert.ToString(lector[0]);
                        clienteActual = lector.GetInt32(1);
                    }
                }

                if (clienteIdExistente > 0 && clienteActual == 0)
                {
                    using (var cmdVinc = new SqlCommand(@"
                        UPDATE dbo.ComercialOportunidad
                        SET ClienteId=@cliente, FechaActualizacion=GETDATE()
                        WHERE Id=@id AND Estado='ACTIVA' AND ClienteId IS NULL", cn, tx))
                    {
                        cmdVinc.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteIdExistente;
                        cmdVinc.Parameters.Add("@id", SqlDbType.Int).Value = datos.OportunidadId;
                        cmdVinc.ExecuteNonQuery();
                    }
                }

                if (!string.Equals(etapaActual, "GANADA", StringComparison.OrdinalIgnoreCase))
                {
                    using (var cmdUpd = new SqlCommand(@"
                        UPDATE dbo.ComercialOportunidad
                        SET Etapa='GANADA', FechaActualizacion=GETDATE()
                        WHERE Id=@id AND Estado='ACTIVA'", cn, tx))
                    {
                        cmdUpd.Parameters.Add("@id", SqlDbType.Int).Value = datos.OportunidadId;
                        cmdUpd.ExecuteNonQuery();
                    }

                    using (var cmdDet = new SqlCommand(@"
                        UPDATE dbo.ComercialOportunidadDetalle
                        SET GanadaFecha=ISNULL(GanadaFecha, CAST(GETDATE() AS DATE)), FechaActualizacion=GETDATE()
                        WHERE OportunidadId=@id", cn, tx))
                    {
                        cmdDet.Parameters.Add("@id", SqlDbType.Int).Value = datos.OportunidadId;
                        cmdDet.ExecuteNonQuery();
                    }

                    using (var cmdHist = new SqlCommand(@"
                        INSERT INTO dbo.ComercialOportunidadEtapaHistorial
                            (OportunidadId, EtapaOrigen, EtapaDestino, UsuarioId)
                        VALUES (@id, @anterior, 'GANADA', @usuario)", cn, tx))
                    {
                        cmdHist.Parameters.Add("@id", SqlDbType.Int).Value = datos.OportunidadId;
                        cmdHist.Parameters.Add("@anterior", SqlDbType.VarChar, 40).Value =
                            string.IsNullOrWhiteSpace(etapaActual) ? (object)DBNull.Value : etapaActual;
                        cmdHist.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                        cmdHist.ExecuteNonQuery();
                    }
                }

                int clienteParaSri = clienteIdExistente > 0 ? clienteIdExistente : clienteActual;
                if (clienteParaSri > 0)
                    TrasladarAccesoSriAlCliente(cn, tx, datos.OportunidadId, clienteParaSri, usuarioId);

                tx.Commit();
            }

            return datos.OportunidadId;
        }

        internal static void TrasladarAccesoSriAlCliente(SqlConnection cn, SqlTransaction tx, int oportunidadId, int clienteId, int actorId)
        {
            int solicitudId;
            int prospectoId;
            int vendedorId;
            byte[] cifrado;
            using (var cmd = new SqlCommand(@"IF OBJECT_ID(N'dbo.PreanalisisIvaProspecto',N'U') IS NOT NULL
                SELECT TOP (1) s.Id,s.ProspectoId,s.VendedorId,s.AccesoSri
                FROM dbo.ComercialOportunidad o
                INNER JOIN dbo.Usuario actor ON actor.usu_secuencial=@actor AND actor.usu_estado='A'
                INNER JOIN dbo.PreanalisisIvaProspecto s WITH (UPDLOCK)
                    ON s.EsClientePotencial=1 AND s.ProspectoId=o.ClientePotencialId
                    AND (s.OportunidadId IS NULL OR s.OportunidadId=o.Id)
                LEFT JOIN dbo.Usuario autor ON autor.usu_secuencial=s.VendedorId
                WHERE o.Id=@oportunidad AND o.ClienteId=@cliente AND o.Estado='ACTIVA' AND o.Etapa='GANADA'
                    AND (actor.tipoUsuario=1 OR (actor.tipoUsuario IN (2,3) AND o.ResponsableUsuarioId=@actor))
                    AND (s.VendedorId=o.ResponsableUsuarioId OR autor.tipoUsuario=1) AND s.AccesoSri IS NOT NULL
                ORDER BY CASE WHEN s.OportunidadId=o.Id THEN 0 ELSE 1 END,
                    CASE WHEN s.VendedorId=o.ResponsableUsuarioId THEN 0 ELSE 1 END, s.FechaActualizacion DESC,s.Id DESC", cn, tx))
            {
                cmd.Parameters.Add("@oportunidad", SqlDbType.Int).Value = oportunidadId;
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                cmd.Parameters.Add("@actor", SqlDbType.Int).Value = actorId;
                using (var lector = cmd.ExecuteReader())
                {
                    if (!lector.Read()) return;
                    solicitudId = lector.GetInt32(0);
                    prospectoId = lector.GetInt32(1);
                    vendedorId = lector.GetInt32(2);
                    cifrado = (byte[])lector[3];
                }
            }

            using (var cmd = new SqlCommand(@"SELECT TOP (1) sec, CONVERT(bit, CASE WHEN
                    NULLIF(LTRIM(RTRIM(NombreUsuario)),'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([Password])),'') IS NOT NULL THEN 1 ELSE 0 END)
                FROM dbo.CLIENTEPASSWORD WITH (UPDLOCK,HOLDLOCK)
                WHERE idCliente=@cliente AND (Institucion=@institucion OR Institucion='SRI')
                ORDER BY 2 DESC,sec", cn, tx))
            {
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                cmd.Parameters.Add("@institucion", SqlDbType.VarChar, 150).Value = OrdenesDevolucionesService.InstitucionSri;
                int credencialId = 0;
                bool completa = false;
                using (var lector = cmd.ExecuteReader())
                {
                    if (lector.Read())
                    {
                        credencialId = lector.GetInt32(0);
                        completa = lector.GetBoolean(1);
                    }
                }

                if (!completa)
                {
                    string[] datos = DescifrarAccesoSri(cifrado, prospectoId, true, vendedorId).Split(new[] { '\n' }, 2);
                    cmd.CommandText = @"IF EXISTS (SELECT 1 FROM (VALUES (@usuarioSri),(@claveSri)) v(texto)
                        WHERE DATALENGTH(CONVERT(varchar(max),v.texto))>@limite
                            OR CONVERT(varbinary(max),v.texto)<>CONVERT(varbinary(max),CONVERT(nvarchar(max),CONVERT(varchar(max),v.texto))))
                        SELECT 0;
                        ELSE BEGIN
                            IF @credencial=0
                                INSERT dbo.CLIENTEPASSWORD (idCliente,Institucion,NombreUsuario,[Password],adicional,DatosAdicionales)
                                VALUES (@cliente,@institucion,@usuarioSri,@claveSri,'','');
                            ELSE
                                UPDATE dbo.CLIENTEPASSWORD SET NombreUsuario=@usuarioSri,[Password]=@claveSri
                                WHERE sec=@credencial AND idCliente=@cliente;
                            SELECT @@ROWCOUNT;
                        END";
                    cmd.Parameters.Add("@credencial", SqlDbType.Int).Value = credencialId;
                    cmd.Parameters.Add("@limite", SqlDbType.Int).Value = MaxLongitudCredencialSri;
                    cmd.Parameters.Add("@usuarioSri", SqlDbType.NVarChar, -1).Value = datos[0];
                    cmd.Parameters.Add("@claveSri", SqlDbType.NVarChar, -1).Value = datos[1];
                    if (Convert.ToInt32(cmd.ExecuteScalar()) != 1)
                        throw new InvalidOperationException("El acceso al SRI no cabe en los campos de credenciales del cliente. Revise el acceso en la ficha.");
                }
            }

            using (var cmd = new SqlCommand(@"UPDATE dbo.PreanalisisIvaProspecto SET AccesoSri=NULL
                WHERE Id=@id AND Estado IN ('FAVORABLE','SIN_CREDITO')", cn, tx))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                cmd.ExecuteNonQuery();
            }
        }

        internal void RegistrarResultado(int id, string estado, decimal? valor, DateTime? inicio, DateTime? fin,
            string observaciones, byte[] version)
        {
            if (!EsAnalista) throw new HttpException(403, "Acceso reservado a Análisis.");
            if (estado != "FAVORABLE" && estado != "INCOMPLETO" && estado != "SIN_CREDITO")
                throw new InvalidOperationException("Seleccione el resultado del preanálisis.");
            observaciones = observaciones.Trim();
            if (observaciones.Length == 0 || observaciones.Length > 2000)
                throw new InvalidOperationException("Indique las observaciones o la información faltante en hasta 2000 caracteres.");
            if (estado == "FAVORABLE")
            {
                if (!valor.HasValue || valor.Value <= 0 || valor.Value >= 10000000000000000m || decimal.Round(valor.Value, 2) != valor.Value)
                    throw new InvalidOperationException("Indique un valor tentativo positivo con hasta dos decimales.");
                if (!inicio.HasValue || !fin.HasValue || inicio.Value.Day != 1 || fin.Value.Day != 1 || inicio.Value > fin.Value)
                    throw new InvalidOperationException("Indique un período inicial y final en orden cronológico.");
            }
            else
            {
                valor = null;
                inicio = fin = null;
            }

            using (var cn = Abrir())
            using (var cmd = new SqlCommand(@"UPDATE s SET Estado=@estado,
                Valor=@valor,PeriodoInicial=@inicio,PeriodoFinal=@fin,Observaciones=@observaciones,
                FechaActualizacion=SYSUTCDATETIME(),ResultadoPendienteLectura=1
                FROM dbo.PreanalisisIvaProspecto s
                WHERE Id=@id AND Estado='ASIGNADO' AND AnalistaId=@usuario AND VersionFila=@version AND " + SolicitudConOrigen, cn))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                cmd.Parameters.Add("@estado", SqlDbType.VarChar, 12).Value = estado;
                var importe = cmd.Parameters.Add("@valor", SqlDbType.Decimal);
                importe.Precision = 18;
                importe.Scale = 2;
                importe.Value = (object)valor ?? DBNull.Value;
                cmd.Parameters.Add("@inicio", SqlDbType.Date).Value = (object)inicio ?? DBNull.Value;
                cmd.Parameters.Add("@fin", SqlDbType.Date).Value = (object)fin ?? DBNull.Value;
                cmd.Parameters.Add("@observaciones", SqlDbType.NVarChar, 2000).Value = observaciones;
                AgregarVersion(cmd, version);
                ExigirCambio(cmd);
            }
        }

        internal void MarcarResultadoLeido(int id, byte[] version)
        {
            ExigirComercial();
            using (var cn = Abrir())
            using (var cmd = new SqlCommand(@"UPDATE s SET ResultadoPendienteLectura=0 FROM dbo.PreanalisisIvaProspecto s
                WHERE Id=@id AND VendedorId=@usuario AND ResultadoPendienteLectura=1 AND VersionFila=@version AND " + SolicitudConOrigen, cn))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                AgregarVersion(cmd, version);
                ExigirCambio(cmd);
            }
        }

        internal static int ContarResultadosNuevos(SqlConnection cn, int vendedorId)
        {
            using (var cmd = new SqlCommand(@"IF OBJECT_ID(N'dbo.PreanalisisIvaProspecto', N'U') IS NOT NULL
                SELECT COUNT(*) FROM dbo.PreanalisisIvaProspecto s WHERE VendedorId=@usuario AND ResultadoPendienteLectura=1 AND " + SolicitudConOrigen, cn))
            {
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = vendedorId;
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        internal DataTable DescargarAdjunto(int archivoId)
        {
            return Consultar(@"SELECT a.Nombre,a.Contenido FROM dbo.PreanalisisIvaProspectoAdjunto a
                INNER JOIN dbo.PreanalisisIvaProspecto s ON s.Id=a.SolicitudId
                WHERE a.Id=@id AND " + AccesoSolicitud, archivoId);
        }

        internal int Enviar(int prospectoId, bool potencial, string tipo, bool usaSri, string usuarioSri, string claveSri,
            IEnumerable<HttpPostedFile> declaraciones, IEnumerable<HttpPostedFile> adicionales, int solicitudId, byte[] version, bool tieneAccesoSri,
            int oportunidadId, int servicioId, IEnumerable<int> periodosRenta)
        {
            ExigirComercial();
            bool esRenta = OrdenesDevolucionesService.EsReclamoRentaId(servicioId);
            if (tipo != "NATURAL" && tipo != "EMPRESA")
                throw new InvalidOperationException("Seleccione el tipo de prospecto.");

            byte[] accesoSri = null;
            bool conservarSri = usaSri && solicitudId > 0 && tieneAccesoSri && usuarioSri.Length == 0 && claveSri.Length == 0;
            if (usaSri && !conservarSri)
            {
                usuarioSri = usuarioSri.Trim();
                if (usuarioSri.Length == 0 || usuarioSri.IndexOfAny(new[] { '\r', '\n' }) >= 0 || string.IsNullOrWhiteSpace(claveSri))
                    throw new InvalidOperationException("Indique el usuario y la contraseña del SRI.");
                if (usuarioSri.Length > MaxLongitudCredencialSri || claveSri.Length > MaxLongitudCredencialSri)
                    throw new InvalidOperationException("El usuario y la contraseña del SRI admiten hasta 50 caracteres cada uno.");
                accesoSri = MachineKey.Protect(Encoding.UTF8.GetBytes(usuarioSri + "\n" + claveSri),
                    ContextoSri(prospectoId, potencial, usuarioId));
            }

            var archivos = LeerAdjuntos(declaraciones, adicionales);
            using (var cn = Abrir())
            using (var tx = cn.BeginTransaction())
            {
                if (solicitudId == 0)
                {
                    using (var cmd = new SqlCommand(BloqueoProspectoPotencial + @"INSERT dbo.PreanalisisIvaProspecto
                        (ProspectoId,EsClientePotencial,VendedorId,TipoProspecto,AccesoSri,Estado,OportunidadId,ServicioPrincipalId)
                        OUTPUT inserted.Id
                        SELECT p.Id,@potencial,@usuario,@tipo,@sri,'PENDIENTE',p.OportunidadId,p.ServicioPrincipalId
                        FROM (" + ProspectoDisponible + @") p
                        WHERE p.ServicioPrincipalId=@servicio AND NOT EXISTS (
                            SELECT 1 FROM dbo.PreanalisisIvaProspecto s WITH (UPDLOCK,HOLDLOCK)
                            WHERE s.EsClientePotencial=@potencial AND s.ProspectoId=@id AND s.VendedorId=@usuario
                              AND (s.OportunidadId=p.OportunidadId OR (p.OportunidadId IS NULL AND s.OportunidadId IS NULL)))", cn, tx))
                    {
                        ParametrosEnvio(cmd, prospectoId, potencial, tipo, accesoSri);
                        cmd.Parameters.Add("@oportunidad", SqlDbType.Int).Value = oportunidadId;
                        cmd.Parameters.Add("@servicio", SqlDbType.Int).Value = servicioId;
                        solicitudId = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                    if (solicitudId == 0)
                        throw new InvalidOperationException("Ya existe una solicitud o cambió el servicio o la disponibilidad. Vuelva a abrir la ficha.");
                }
                else
                {
                    using (var cmd = new SqlCommand(BloqueoProspectoPotencial + @"UPDATE s
                        SET TipoProspecto=@tipo, AccesoSri=CASE WHEN @conservar=1 THEN AccesoSri ELSE @sri END,
                            Estado='PENDIENTE', CoordinadorId=NULL, AnalistaId=NULL,
                            FechaActualizacion=SYSUTCDATETIME(), ResultadoPendienteLectura=0
                        FROM dbo.PreanalisisIvaProspecto s
                        WHERE Id=@solicitud AND ProspectoId=@id AND EsClientePotencial=@potencial AND VendedorId=@usuario
                        AND Estado='INCOMPLETO' AND VersionFila=@version
                        AND (@conservar=0 OR AccesoSri IS NOT NULL) AND " + SolicitudConOrigen, cn, tx))
                    {
                        ParametrosEnvio(cmd, prospectoId, potencial, tipo, accesoSri);
                        cmd.Parameters.Add("@solicitud", SqlDbType.Int).Value = solicitudId;
                        cmd.Parameters.Add("@conservar", SqlDbType.Bit).Value = conservarSri;
                        AgregarVersion(cmd, version);
                        ExigirCambio(cmd);
                    }
                }

                if (esRenta)
                    ReclamoRentaPeriodosService.GuardarPeriodosPreanalisis(cn, tx, solicitudId, periodosRenta, usuarioId);

                using (var cmd = new SqlCommand(@"INSERT dbo.PreanalisisIvaProspectoAdjunto (SolicitudId,Declaracion,Nombre,Huella,Contenido)
                    SELECT @id,@declaracion,@nombre,@huella,@contenido
                    WHERE NOT EXISTS (SELECT 1 FROM dbo.PreanalisisIvaProspectoAdjunto
                                      WHERE SolicitudId=@id AND Declaracion=@declaracion AND Huella=@huella)", cn, tx))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                    var declaracion = cmd.Parameters.Add("@declaracion", SqlDbType.Bit);
                    var nombre = cmd.Parameters.Add("@nombre", SqlDbType.NVarChar, 180);
                    var huella = cmd.Parameters.Add("@huella", SqlDbType.Binary, 32);
                    var contenido = cmd.Parameters.Add("@contenido", SqlDbType.VarBinary, -1);
                    foreach (var archivo in archivos)
                    {
                        declaracion.Value = archivo.Declaracion;
                        nombre.Value = archivo.Nombre;
                        huella.Value = archivo.Huella;
                        contenido.Value = archivo.Contenido;
                        cmd.ExecuteNonQuery();
                    }
                }

                using (var cmd = new SqlCommand(@"SELECT COUNT(*), COUNT(CASE WHEN Declaracion=1 THEN 1 END)
                    FROM dbo.PreanalisisIvaProspectoAdjunto WHERE SolicitudId=@id", cn, tx))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = solicitudId;
                    using (var lector = cmd.ExecuteReader())
                    {
                        lector.Read();
                        if (lector.GetInt32(0) > MaxAdjuntos)
                            throw new InvalidOperationException("La solicitud admite hasta 30 archivos.");
                        if (!esRenta && !usaSri && lector.GetInt32(1) < 3)
                            throw new InvalidOperationException("Sin acceso al SRI, adjunte las tres últimas declaraciones de IVA en archivos distintos.");
                    }
                }
                tx.Commit();
            }
            return solicitudId;
        }

        private static string[] ContextoSri(int prospectoId, bool potencial, int vendedorId)
        {
            var cultura = System.Globalization.CultureInfo.InvariantCulture;
            return new[] { PropositoSri, potencial ? "CRM" : "Superintendencia", prospectoId.ToString(cultura), vendedorId.ToString(cultura) };
        }

        private void ParametrosEnvio(SqlCommand cmd, int prospectoId, bool potencial, string tipo, byte[] accesoSri)
        {
            cmd.Parameters.Add("@id", SqlDbType.Int).Value = prospectoId;
            cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
            cmd.Parameters.Add("@perfil", SqlDbType.Int).Value = perfil;
            cmd.Parameters.Add("@potencial", SqlDbType.Bit).Value = potencial;
            cmd.Parameters.Add("@tipo", SqlDbType.VarChar, 8).Value = tipo;
            cmd.Parameters.Add("@sri", SqlDbType.VarBinary, -1).Value = (object)accesoSri ?? DBNull.Value;
        }

        private void ExigirComercial()
        {
            if (!PuedeSolicitar) throw new HttpException(403, "Acceso reservado a Comercial y al administrador.");
        }

        private static SqlConnection Abrir()
        {
            var cn = new SqlConnection(ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString);
            try { cn.Open(); return cn; }
            catch { cn.Dispose(); throw; }
        }

        private static void AgregarVersion(SqlCommand cmd, byte[] version)
        {
            if (version == null || version.Length != 8)
                throw new InvalidOperationException("Vuelva a abrir la solicitud antes de guardar.");
            cmd.Parameters.Add("@version", SqlDbType.Timestamp, 8).Value = version;
        }

        private static void ExigirCambio(SqlCommand cmd)
        {
            if (cmd.ExecuteNonQuery() != 1)
                throw new InvalidOperationException("La solicitud cambió o ya no está disponible para esta acción. Vuelva a abrirla.");
        }

        private static List<Adjunto> LeerAdjuntos(IEnumerable<HttpPostedFile> declaraciones, IEnumerable<HttpPostedFile> adicionales)
        {
            var archivos = new List<Adjunto>();
            int bytes = 0;
            using (var sha = SHA256.Create())
            {
                foreach (bool esDeclaracion in new[] { true, false })
                foreach (var archivo in esDeclaracion ? declaraciones : adicionales)
                {
                    if (string.IsNullOrEmpty(archivo.FileName)) continue;
                    if (archivo.ContentLength <= 0 || archivo.ContentLength > MaxBytesEnvio - bytes)
                        throw new InvalidOperationException("Los archivos deben contener datos y pesar hasta 8 MB en total por envío.");
                    if (archivos.Count >= MaxAdjuntos)
                        throw new InvalidOperationException("La solicitud admite hasta 30 archivos.");
                    bytes += archivo.ContentLength;
                    string nombre = archivo.FileName.Substring(archivo.FileName.LastIndexOfAny(new[] { '/', '\\' }) + 1);
                    if (nombre.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                        throw new InvalidOperationException("El nombre del archivo contiene caracteres no permitidos.");
                    if (nombre.Length == 0 || nombre.Length > 180)
                        throw new InvalidOperationException("El nombre del archivo debe tener hasta 180 caracteres.");
                    string extension = Path.GetExtension(nombre).ToLowerInvariant();
                    if (extension != ".pdf" && (esDeclaracion ||
                        Array.IndexOf(new[] { ".png", ".jpg", ".jpeg", ".xlsx", ".docx", ".xml", ".csv" }, extension) < 0))
                        throw new InvalidOperationException("Use PDF para las declaraciones y uno de los formatos indicados para los documentos adicionales.");
                    using (var lector = new BinaryReader(archivo.InputStream, Encoding.UTF8, true))
                    {
                        byte[] contenido = lector.ReadBytes(archivo.ContentLength);
                        if (contenido.Length != archivo.ContentLength)
                            throw new InvalidOperationException("Uno de los archivos se recibió incompleto. Vuelva a adjuntarlo.");
                        if (extension == ".pdf") DevolucionDocumentalService.ValidarArchivo(nombre, contenido);
                        archivos.Add(new Adjunto
                        {
                            Declaracion = esDeclaracion,
                            Nombre = nombre,
                            Contenido = contenido,
                            Huella = CalcularHuellaArchivo(sha, nombre, contenido)
                        });
                    }
                }
            }
            return archivos;
        }

        private static byte[] CalcularHuellaArchivo(SHA256 sha, string nombre, byte[] contenido)
        {
            byte[] prefijo = Encoding.UTF8.GetBytes((nombre ?? string.Empty).ToLowerInvariant() + "|");
            byte[] buffer = new byte[prefijo.Length + contenido.Length];
            Buffer.BlockCopy(prefijo, 0, buffer, 0, prefijo.Length);
            Buffer.BlockCopy(contenido, 0, buffer, prefijo.Length, contenido.Length);
            return sha.ComputeHash(buffer);
        }

        private sealed class Adjunto
        {
            internal bool Declaracion;
            internal string Nombre;
            internal byte[] Contenido;
            internal byte[] Huella;
        }

        private DataTable Consultar(string sql, int id, bool potencial = false, int prospectoId = 0, int oportunidadId = 0)
        {
            using (var cn = Abrir())
            using (var cmd = new SqlCommand(sql, cn))
            using (var adapter = new SqlDataAdapter(cmd))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = id;
                cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                cmd.Parameters.Add("@perfil", SqlDbType.Int).Value = perfil;
                cmd.Parameters.Add("@potencial", SqlDbType.Bit).Value = potencial;
                cmd.Parameters.Add("@prospecto", SqlDbType.Int).Value = prospectoId;
                cmd.Parameters.Add("@oportunidad", SqlDbType.Int).Value = oportunidadId;
                var tabla = new DataTable();
                adapter.Fill(tabla);
                return tabla;
            }
        }
    }
}
