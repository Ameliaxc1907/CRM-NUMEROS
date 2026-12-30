using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Threading;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Clases
{
    /// <summary>
    /// Servicio global aditivo de almacenamiento en OneDrive para nuevos flujos del CRM.
    /// Delega 100% de la autenticación OAuth, renovación de tokens y llamadas a Microsoft Graph
    /// en Cliente360CloudStorage sin modificar ni duplicar la conexión existente.
    /// </summary>
    public static class OneDriveStorageService
    {
        public const string Prefijo = Cliente360CloudStorage.Prefijo;

        /// <summary>Indica si una referencia documental corresponde a OneDrive.</summary>
        public static bool EsReferencia(string ruta)
        {
            return Cliente360CloudStorage.EsReferencia(ruta);
        }

        /// <summary>Indica si la conexión existente con OneDrive está activa.</summary>
        public static bool EstaConectado()
        {
            return Cliente360CloudStorage.EstaConectado();
        }

        /// <summary>Sube un archivo de cliente desde un array de bytes. Lanza excepción si OneDrive no está disponible.</summary>
        public static string SubirBytesCliente(int codCliente, string categoria, string nombreArchivo, byte[] contenido)
        {
            if (contenido == null || contenido.Length == 0)
                throw new InvalidOperationException("El archivo a subir está vacío.");

            if (codCliente <= 0)
                throw new InvalidOperationException("No se pudo identificar el cliente propietario del documento.");

            if (!Cliente360CloudStorage.EstaConectado())
                throw new InvalidOperationException("El almacenamiento en la nube (OneDrive) no está conectado. No se guardó el documento en el servidor local.");

            string nombreCliente = ObtenerNombreCliente(codCliente);
            string catNorm = NormalizarCategoria(categoria);
            string nombreSeguro = LimpiarNombreArchivo(nombreArchivo);

            return EjecutarConReintento(() =>
            {
                using (var ms = new MemoryStream(contenido, writable: false))
                {
                    return Cliente360CloudStorage.SubirArchivo(codCliente, nombreCliente, catNorm, nombreSeguro, ms, contenido.LongLength);
                }
            });
        }

        /// <summary>Sube un archivo de cliente desde un Stream. Si el Stream es seekable, permite reintento transitorio.</summary>
        public static string SubirStreamCliente(int codCliente, string categoria, string nombreArchivo, Stream stream, long length)
        {
            if (stream == null || length <= 0)
                throw new InvalidOperationException("El archivo a subir está vacío.");

            if (codCliente <= 0)
                throw new InvalidOperationException("No se pudo identificar el cliente propietario del documento.");

            if (!Cliente360CloudStorage.EstaConectado())
                throw new InvalidOperationException("El almacenamiento en la nube (OneDrive) no está conectado. No se guardó el documento en el servidor local.");

            string nombreCliente = ObtenerNombreCliente(codCliente);
            string catNorm = NormalizarCategoria(categoria);
            string nombreSeguro = LimpiarNombreArchivo(nombreArchivo);

            if (!stream.CanSeek)
                return Cliente360CloudStorage.SubirArchivo(codCliente, nombreCliente, catNorm, nombreSeguro, stream, length);

            long posInicial = stream.Position;
            return EjecutarConReintento(() =>
            {
                stream.Position = posInicial;
                return Cliente360CloudStorage.SubirArchivo(codCliente, nombreCliente, catNorm, nombreSeguro, stream, length);
            });
        }

        /// <summary>Sube un archivo sin cliente asociado (ej. prospecto comercial) usando la carpeta reservada del módulo.</summary>
        public static string SubirBytesSinCliente(string etiquetaCarpeta, string categoria, string nombreArchivo, byte[] contenido)
        {
            if (contenido == null || contenido.Length == 0)
                throw new InvalidOperationException("El archivo a subir está vacío.");
            if (!Cliente360CloudStorage.EstaConectado())
                throw new InvalidOperationException("El almacenamiento en la nube (OneDrive) no está conectado. No se guardó el documento en el servidor local.");

            string etiqueta = string.IsNullOrWhiteSpace(etiquetaCarpeta) ? "SIN_CLIENTE" : etiquetaCarpeta.Trim();
            string catNorm = NormalizarCategoria(categoria);
            string nombreSeguro = LimpiarNombreArchivo(nombreArchivo);

            return EjecutarConReintento(() =>
            {
                using (var ms = new MemoryStream(contenido, writable: false))
                {
                    return Cliente360CloudStorage.SubirArchivo(0, etiqueta, catNorm, nombreSeguro, ms, contenido.LongLength);
                }
            });
        }

        /// <summary>Sube un stream sin cliente asociado (ej. prospecto comercial).</summary>
        public static string SubirStreamSinCliente(string etiquetaCarpeta, string categoria, string nombreArchivo, Stream stream, long length)
        {
            if (stream == null || length <= 0)
                throw new InvalidOperationException("El archivo a subir está vacío.");
            if (!Cliente360CloudStorage.EstaConectado())
                throw new InvalidOperationException("El almacenamiento en la nube (OneDrive) no está conectado. No se guardó el documento en el servidor local.");

            string etiqueta = string.IsNullOrWhiteSpace(etiquetaCarpeta) ? "SIN_CLIENTE" : etiquetaCarpeta.Trim();
            string catNorm = NormalizarCategoria(categoria);
            string nombreSeguro = LimpiarNombreArchivo(nombreArchivo);

            if (!stream.CanSeek)
                return Cliente360CloudStorage.SubirArchivo(0, etiqueta, catNorm, nombreSeguro, stream, length);

            long posInicial = stream.Position;
            return EjecutarConReintento(() =>
            {
                stream.Position = posInicial;
                return Cliente360CloudStorage.SubirArchivo(0, etiqueta, catNorm, nombreSeguro, stream, length);
            });
        }

        /// <summary>Resuelve codCliente desde dbo.GTORDENESDEVOLUCIONES.Id -> GTCLIENTESSERVICIOS.idCliente.</summary>
        public static int ResolverClientePorOrden(int ordenId)
        {
            if (ordenId <= 0) return 0;
            try
            {
                var cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"]
                    ?? ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"];
                if (cs == null) return 0;
                using (var cn = new SqlConnection(cs.ConnectionString))
                using (var cmd = new SqlCommand(@"SELECT TOP 1 ISNULL(V.idCliente, 0)
FROM dbo.GTORDENESDEVOLUCIONES O
INNER JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = O.VentaId
WHERE O.Id = @ordenId", cn))
                {
                    cmd.Parameters.Add("@ordenId", SqlDbType.Int).Value = ordenId;
                    cn.Open();
                    object val = cmd.ExecuteScalar();
                    return val == null || val == DBNull.Value ? 0 : Convert.ToInt32(val);
                }
            }
            catch { return 0; }
        }

        /// <summary>Resuelve codCliente desde dbo.GTCLIENTESSERVICIOS.sec.</summary>
        public static int ResolverClientePorVenta(int ventaId)
        {
            if (ventaId <= 0) return 0;
            try
            {
                var cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"]
                    ?? ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"];
                if (cs == null) return 0;
                using (var cn = new SqlConnection(cs.ConnectionString))
                using (var cmd = new SqlCommand("SELECT TOP 1 ISNULL(idCliente, 0) FROM dbo.GTCLIENTESSERVICIOS WHERE sec = @sec", cn))
                {
                    cmd.Parameters.Add("@sec", SqlDbType.Int).Value = ventaId;
                    cn.Open();
                    object val = cmd.ExecuteScalar();
                    return val == null || val == DBNull.Value ? 0 : Convert.ToInt32(val);
                }
            }
            catch { return 0; }
        }

        /// <summary>Resuelve codCliente desde ComercialOportunidad o ServicioClienteSeguimiento.</summary>
        public static int ResolverClientePorOportunidad(int idOrigen, bool esServicioCliente)
        {
            if (idOrigen <= 0) return 0;
            try
            {
                var cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"]
                    ?? ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"];
                if (cs == null) return 0;
                string sql = esServicioCliente
                    ? "SELECT TOP 1 ISNULL(ClienteId, 0) FROM dbo.ServicioClienteSeguimiento WHERE Id = @id"
                    : "SELECT TOP 1 ISNULL(ClienteId, 0) FROM dbo.ComercialOportunidad WHERE Id = @id";
                using (var cn = new SqlConnection(cs.ConnectionString))
                using (var cmd = new SqlCommand(sql, cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = idOrigen;
                    cn.Open();
                    object val = cmd.ExecuteScalar();
                    return val == null || val == DBNull.Value ? 0 : Convert.ToInt32(val);
                }
            }
            catch { return 0; }
        }

        /// <summary>Descarga un archivo de OneDrive como array de bytes.</summary>
        public static byte[] DescargarBytes(string referencia)
        {
            if (!Cliente360CloudStorage.EsReferencia(referencia))
                throw new InvalidOperationException("La referencia documental no corresponde a OneDrive.");
            return Cliente360CloudStorage.DescargarBytes(referencia);
        }

        /// <summary>Elimina un archivo en OneDrive si existe (útil para rollback compensatorio cuando falla SQL).</summary>
        public static void EliminarSiExiste(string referencia)
        {
            Cliente360CloudStorage.EliminarSiExiste(referencia);
        }

        /// <summary>Obtiene el nombre/razón social real de dbo.CLIENTES usando codCliente.</summary>
        public static string ObtenerNombreCliente(int codCliente)
        {
            if (codCliente <= 0) return string.Empty;
            try
            {
                var cs = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"]
                    ?? ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"];
                if (cs == null) return string.Empty;

                using (var cn = new SqlConnection(cs.ConnectionString))
                using (var cmd = new SqlCommand("SELECT TOP 1 LTRIM(RTRIM(ISNULL(nombreRazonSocial, ''))) FROM dbo.CLIENTES WHERE codCliente = @codCliente", cn))
                {
                    cmd.Parameters.Add("@codCliente", SqlDbType.Int).Value = codCliente;
                    cn.Open();
                    object val = cmd.ExecuteScalar();
                    return val == null || val == DBNull.Value ? string.Empty : Convert.ToString(val).Trim();
                }
            }
            catch
            {
                return string.Empty;
            }
        }

        private static string NormalizarCategoria(string categoria)
        {
            string c = (categoria ?? "OTROS").Trim().ToUpperInvariant();
            if (string.IsNullOrEmpty(c)) return "OTROS";
            foreach (char ch in new[] { '/', '\\', '?', '#', ':', '*', '"', '<', '>', '|' })
                c = c.Replace(ch.ToString(), " ");
            while (c.Contains("  ")) c = c.Replace("  ", " ");
            return string.IsNullOrWhiteSpace(c) ? "OTROS" : c.Trim();
        }

        private static string LimpiarNombreArchivo(string nombreArchivo)
        {
            string n = Path.GetFileName((nombreArchivo ?? "").Trim());
            if (string.IsNullOrWhiteSpace(n))
                throw new InvalidOperationException("El nombre del archivo no es válido.");
            foreach (char ch in new[] { '/', '\\', '?', '#', ':', '*', '"', '<', '>', '|', '|' })
                n = n.Replace(ch.ToString(), "_");
            return n.Trim();
        }

        private static string EjecutarConReintento(Func<string> operacion)
        {
            const int maxIntentos = 3;
            Exception ultimoError = null;
            for (int intento = 1; intento <= maxIntentos; intento++)
            {
                try
                {
                    return operacion();
                }
                catch (InvalidOperationException ex)
                {
                    ultimoError = ex;
                    if (!EsErrorTransitorio(ex.Message) || intento == maxIntentos)
                        throw;
                    Thread.Sleep(400 * intento);
                }
            }
            throw ultimoError ?? new InvalidOperationException("No se pudo completar la carga en OneDrive.");
        }

        private static bool EsErrorTransitorio(string mensaje)
        {
            if (string.IsNullOrEmpty(mensaje)) return false;
            return mensaje.Contains("(429)")
                || mensaje.Contains("(502)")
                || mensaje.Contains("(503)")
                || mensaje.Contains("(504)");
        }
    }
}
