using System;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Hosting;

namespace AspxMvc.GestionTributaria
{
    public sealed class DocumentoFirmadoClienteDto
    {
        public int AtencionId { get; set; }
        public int ClienteId { get; set; }
        public int VentaId { get; set; }
        public int OrdenId { get; set; }
        public int ServicioId { get; set; }
        public string TipoDocumental { get; set; }
        public string NombreArchivo { get; set; }
        public string RutaVirtual { get; set; }
        public DateTime FechaCarga { get; set; }
        public int UsuarioId { get; set; }
        public string UsuarioNombre { get; set; }
        public int Version { get; set; }
        public string HashSha256 { get; set; }
        public int TamanoBytes { get; set; }
        public bool ArchivoConfirmadoEnDisco { get; set; }
        public string EnlaceDescarga { get; set; }
    }

    /// <summary>
    /// Gestiona la carga obligatoria, validación, idempotencia y consulta del documento firmado
    /// por el cliente en Cliente 360 (Xperticia360Atencion) para cierre de venta definitiva
    /// de los Servicios 66 y 67.
    /// </summary>
    public static class DocumentoFirmadoClienteService
    {
        public const string TipoAtencionDocumentoFirmado = "Documento firmado del cliente";
        public const int TamanoMaximoBytes = 10 * 1024 * 1024; // 10 MB
        private static readonly string[] ExtensionesPermitidas = { ".pdf", ".jpg", ".jpeg", ".png", ".webp" };

        private static string CadenaConexion
        {
            get { return ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString; }
        }

        public static void ValidarArchivo(string nombreArchivo, byte[] contenido)
        {
            if (string.IsNullOrWhiteSpace(nombreArchivo) || contenido == null || contenido.Length == 0)
                throw new InvalidOperationException("Debe adjuntar el documento firmado por el cliente para continuar.");

            string ext = (Path.GetExtension(nombreArchivo) ?? string.Empty).Trim().ToLowerInvariant();
            if (!ExtensionesPermitidas.Contains(ext))
                throw new InvalidOperationException("El formato del documento no está permitido. Formatos permitidos: PDF, JPG, JPEG, PNG, WEBP.");

            if (contenido.Length > TamanoMaximoBytes)
                throw new InvalidOperationException("El archivo supera el tamaño máximo permitido (10 MB).");

            if (!FirmaBinariaValida(ext, contenido))
                throw new InvalidOperationException("El contenido del archivo no corresponde al formato declarado (" + ext.TrimStart('.').ToUpperInvariant() + ").");
        }

        public static bool TieneDocumentoFirmadoAlmacenadoEnCliente360(int ventaId)
        {
            var doc = ObtenerUltimoAlmacenado(ventaId);
            return doc != null && doc.AtencionId > 0 && doc.ArchivoConfirmadoEnDisco;
        }

        public static DocumentoFirmadoClienteDto ObtenerUltimoAlmacenado(int ventaId, int usuarioEnlace = 0)
        {
            if (ventaId <= 0) return null;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                var doc = BuscarUltimoEnCliente360(cn, null, ventaId);
                if (doc != null && usuarioEnlace > 0 && doc.ArchivoConfirmadoEnDisco)
                {
                    try { doc.EnlaceDescarga = Cliente360DocumentosService.CrearEnlace(doc.ClienteId, usuarioEnlace, "GESTION", doc.AtencionId); }
                    catch { doc.EnlaceDescarga = string.Empty; }
                }
                return doc;
            }
        }

        public static DocumentoFirmadoClienteDto AlmacenarEnCliente360(
            int ventaId, string nombreArchivoOriginal, string contentType, byte[] contenido, int usuarioId)
        {
            if (ventaId <= 0)
                throw new InvalidOperationException("Identificador de venta definitiva no válido.");
            if (usuarioId <= 0)
                throw new InvalidOperationException("Sesión de usuario no válida para cargar el documento.");

            ValidarArchivo(nombreArchivoOriginal, contenido);

            string nombreLimpio = Path.GetFileName(nombreArchivoOriginal).Trim();
            string ext = (Path.GetExtension(nombreLimpio) ?? ".pdf").Trim().ToLowerInvariant();
            string tipoMime = ResolverMime(ext, contentType);
            string sha256 = CalcularSha256(contenido);

            string rutaFisicaNueva = null;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction())
                {
                    try
                    {
                        int clienteId, ordenId, servicioId;
                        string razonSocial, identificacion, servicioNombre;
                        using (var cmdInfo = new SqlCommand(@"
                            SELECT TOP 1
                                V.idCliente,
                                O.Id AS OrdenId,
                                V.idServicio,
                                ISNULL(C.nombreRazonSocial, N'') AS RazonSocial,
                                ISNULL(C.numeroIdentificacion, N'') AS Identificacion,
                                ISNULL(S.descripcion, N'') AS ServicioNombre,
                                ISNULL(O.Estado, N'') AS EstadoOrden
                            FROM dbo.GTCLIENTESSERVICIOS V WITH (HOLDLOCK)
                            INNER JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId = V.sec
                            INNER JOIN dbo.CLIENTES C ON C.codCliente = V.idCliente
                            INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = V.idServicio
                            WHERE V.sec = @ventaId
                              AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
                              AND ISNULL(V.estado, '') NOT IN ('ELIMINADO', 'COTIZACION');", cn, tx))
                        {
                            cmdInfo.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                            using (var rd = cmdInfo.ExecuteReader())
                            {
                                if (!rd.Read())
                                    throw new InvalidOperationException("No se encontró la solicitud/venta activa #" + ventaId + " para asociar el documento firmado.");
                                servicioId = Convert.ToInt32(rd["idServicio"]);
                                if (!OrdenesDevolucionesService.EsServicioRetencionIvaId(servicioId))
                                    throw new InvalidOperationException("La carga obligatoria de documento firmado aplica únicamente a los servicios 66 y 67.");
                                if (string.Equals(Convert.ToString(rd["EstadoOrden"]).Trim(), "CANCELAR", StringComparison.OrdinalIgnoreCase))
                                    throw new InvalidOperationException("No se puede cargar un documento firmado sobre una orden cancelada.");

                                clienteId = Convert.ToInt32(rd["idCliente"]);
                                ordenId = Convert.ToInt32(rd["OrdenId"]);
                                razonSocial = Convert.ToString(rd["RazonSocial"]).Trim();
                                identificacion = Convert.ToString(rd["Identificacion"]).Trim();
                                servicioNombre = Convert.ToString(rd["ServicioNombre"]).Trim();
                            }
                        }

                        // Idempotencia: si el mismo archivo (SHA256) ya está almacenado y confirmado en Cliente 360, no duplicar.
                        var previo = BuscarUltimoEnCliente360(cn, tx, ventaId);
                        if (previo != null && previo.ArchivoConfirmadoEnDisco
                            && string.Equals(previo.HashSha256, sha256, StringComparison.OrdinalIgnoreCase))
                        {
                            tx.Commit();
                            try { previo.EnlaceDescarga = Cliente360DocumentosService.CrearEnlace(previo.ClienteId, usuarioId, "GESTION", previo.AtencionId); }
                            catch { previo.EnlaceDescarga = string.Empty; }
                            return previo;
                        }

                        int nuevaVersion = previo == null ? 1 : previo.Version + 1;
                        string carpetaFisica = ResolverCarpetaCliente360();
                        Directory.CreateDirectory(carpetaFisica);
                        string nombreSeguro = Guid.NewGuid().ToString("N") + ext;
                        rutaFisicaNueva = Path.Combine(carpetaFisica, nombreSeguro);
                        string rutaVirtual = "~/Uploads/Xperticia360/" + nombreSeguro;

                        File.WriteAllBytes(rutaFisicaNueva, contenido);
                        if (!File.Exists(rutaFisicaNueva) || new FileInfo(rutaFisicaNueva).Length != contenido.Length)
                            throw new IOException("No se pudo confirmar la escritura física del documento en Cliente 360.");

                        string comentario = string.Format(CultureInfo.InvariantCulture,
                            "Documento firmado del cliente para cierre de venta definitiva. Venta #{0}. Orden #{1}. Servicio #{2} ({3}). Cliente: {4} ({5}). Versión: v{6}. SHA256: {7}",
                            ventaId, ordenId, servicioId, servicioNombre, razonSocial, identificacion, nuevaVersion, sha256);
                        if (comentario.Length > 2000) comentario = comentario.Substring(0, 2000);

                        int atencionId;
                        using (var cmdIns = new SqlCommand(@"
                            INSERT INTO dbo.Xperticia360Atencion
                                (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Comentario,
                                 ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes, Estado)
                            VALUES
                                (@clienteId, @usuarioId, GETDATE(), @tipo, @comentario,
                                 @archivoNombre, @archivoRuta, @archivoTipo, @tamano, N'RESUELTO');
                            SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                        {
                            cmdIns.Parameters.Add("@clienteId", SqlDbType.Int).Value = clienteId;
                            cmdIns.Parameters.Add("@usuarioId", SqlDbType.Int).Value = usuarioId;
                            cmdIns.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionDocumentoFirmado;
                            cmdIns.Parameters.Add("@comentario", SqlDbType.NVarChar, 2000).Value = comentario;
                            cmdIns.Parameters.Add("@archivoNombre", SqlDbType.NVarChar, 255).Value = nombreLimpio;
                            cmdIns.Parameters.Add("@archivoRuta", SqlDbType.NVarChar, 500).Value = rutaVirtual;
                            cmdIns.Parameters.Add("@archivoTipo", SqlDbType.NVarChar, 100).Value = tipoMime;
                            cmdIns.Parameters.Add("@tamano", SqlDbType.Int).Value = contenido.Length;
                            atencionId = Convert.ToInt32(cmdIns.ExecuteScalar());
                        }

                        if (atencionId <= 0)
                            throw new InvalidOperationException("No se pudo almacenar el documento en Cliente 360. Intente nuevamente.");

                        // Trazabilidad en historial de gestión de la orden
                        using (var cmdHist = new SqlCommand(@"
                            IF OBJECT_ID('dbo.GTOrdenDevolucionHistorial','U') IS NOT NULL
                            BEGIN
                                INSERT INTO dbo.GTOrdenDevolucionHistorial
                                    (OrdenId, Etapa, Departamento, Aceptacion, Observaciones, Evidencia, UsuarioId, Fecha)
                                SELECT TOP 1 G.OrdenId, G.Etapa, G.Departamento, G.Aceptacion, @obs, @evidencia, @usuario, GETDATE()
                                FROM dbo.GTOrdenDevolucionGestion G
                                WHERE G.OrdenId = @ordenId;
                            END", cn, tx))
                        {
                            cmdHist.Parameters.Add("@ordenId", SqlDbType.Int).Value = ordenId;
                            cmdHist.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value =
                                "Documento firmado del cliente almacenado en Cliente 360 (Atención #" + atencionId + ", v" + nuevaVersion + ", Archivo: " + nombreLimpio + ").";
                            cmdHist.Parameters.Add("@evidencia", SqlDbType.NVarChar, 500).Value = rutaVirtual;
                            cmdHist.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                            cmdHist.ExecuteNonQuery();
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        if (!string.IsNullOrEmpty(rutaFisicaNueva) && File.Exists(rutaFisicaNueva))
                        {
                            try { File.Delete(rutaFisicaNueva); } catch { }
                        }
                        throw;
                    }
                }
            }

            // Confirmación obligatoria de almacenamiento real en Cliente 360
            var confirmado = ObtenerUltimoAlmacenado(ventaId, usuarioId);
            if (confirmado == null || confirmado.AtencionId <= 0 || !confirmado.ArchivoConfirmadoEnDisco)
                throw new InvalidOperationException("No se pudo almacenar el documento en Cliente 360. Intente nuevamente.");
            return confirmado;
        }

        private static DocumentoFirmadoClienteDto BuscarUltimoEnCliente360(SqlConnection cn, SqlTransaction tx, int ventaId)
        {
            const string sql = @"
                SELECT TOP 1
                    A.Id AS AtencionId,
                    A.ClienteId,
                    A.UsuarioId,
                    COALESCE(NULLIF(LTRIM(RTRIM(U.usu_nombre)), N''), N'Usuario #' + CONVERT(NVARCHAR(20), A.UsuarioId)) AS UsuarioNombre,
                    A.FechaAtencion,
                    A.ArchivoNombre,
                    A.ArchivoRuta,
                    ISNULL(A.ArchivoTamanoBytes, 0) AS TamanoBytes,
                    ISNULL(A.Comentario, N'') AS Comentario,
                    V.idServicio AS ServicioId,
                    ISNULL(O.Id, 0) AS OrdenId
                FROM dbo.Xperticia360Atencion A WITH (HOLDLOCK)
                INNER JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = @ventaId AND V.idCliente = A.ClienteId
                LEFT JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId = V.sec
                LEFT JOIN dbo.Usuario U ON U.usu_secuencial = A.UsuarioId
                WHERE A.TipoAtencion = @tipo
                  AND A.Estado = N'RESUELTO'
                  AND NULLIF(LTRIM(RTRIM(A.ArchivoRuta)), N'') IS NOT NULL
                  AND CHARINDEX(N'Venta #' + CONVERT(NVARCHAR(20), @ventaId) + N'.', A.Comentario) > 0
                ORDER BY A.Id DESC;";

            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionDocumentoFirmado;
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return null;
                    string rutaVirtual = Convert.ToString(rd["ArchivoRuta"]).Trim();
                    string rutaFisica = ResolverRutaFisica(rutaVirtual);
                    string comentario = Convert.ToString(rd["Comentario"]);

                    return new DocumentoFirmadoClienteDto
                    {
                        AtencionId = Convert.ToInt32(rd["AtencionId"]),
                        ClienteId = Convert.ToInt32(rd["ClienteId"]),
                        VentaId = ventaId,
                        OrdenId = Convert.ToInt32(rd["OrdenId"]),
                        ServicioId = Convert.ToInt32(rd["ServicioId"]),
                        TipoDocumental = TipoAtencionDocumentoFirmado,
                        NombreArchivo = Convert.ToString(rd["ArchivoNombre"]).Trim(),
                        RutaVirtual = rutaVirtual,
                        FechaCarga = Convert.ToDateTime(rd["FechaAtencion"]),
                        UsuarioId = Convert.ToInt32(rd["UsuarioId"]),
                        UsuarioNombre = Convert.ToString(rd["UsuarioNombre"]).Trim(),
                        Version = ExtraerVersion(comentario),
                        HashSha256 = ExtraerSha256(comentario),
                        TamanoBytes = Convert.ToInt32(rd["TamanoBytes"]),
                        ArchivoConfirmadoEnDisco = !string.IsNullOrEmpty(rutaFisica) && File.Exists(rutaFisica)
                    };
                }
            }
        }

        private static string ResolverCarpetaCliente360()
        {
            string virtualPath = HostingEnvironment.MapPath("~/Uploads/Xperticia360");
            if (!string.IsNullOrWhiteSpace(virtualPath)) return virtualPath;
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uploads", "Xperticia360");
        }

        private static string ResolverRutaFisica(string rutaVirtual)
        {
            if (string.IsNullOrWhiteSpace(rutaVirtual)) return null;
            string limpia = rutaVirtual.Trim();
            string fisica = HostingEnvironment.MapPath(limpia);
            if (!string.IsNullOrWhiteSpace(fisica)) return fisica;
            string nombre = Path.GetFileName(limpia.Replace('/', Path.DirectorySeparatorChar));
            return string.IsNullOrWhiteSpace(nombre)
                ? null
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uploads", "Xperticia360", nombre);
        }

        private static bool FirmaBinariaValida(string ext, byte[] bytes)
        {
            if (bytes.Length < 4) return false;
            if (ext == ".pdf")
                return bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46; // %PDF
            if (ext == ".png")
                return bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;
            if (ext == ".jpg" || ext == ".jpeg")
                return bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
            if (ext == ".webp")
                return bytes.Length >= 12 && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
                    && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50;
            return false;
        }

        private static string ResolverMime(string ext, string contentType)
        {
            if (!string.IsNullOrWhiteSpace(contentType) && contentType.Length <= 100)
                return contentType.Trim();
            switch (ext)
            {
                case ".pdf": return "application/pdf";
                case ".png": return "image/png";
                case ".webp": return "image/webp";
                default: return "image/jpeg";
            }
        }

        private static int ExtraerVersion(string comentario)
        {
            var m = Regex.Match(comentario ?? string.Empty, @"Versión:\s*v(\d+)", RegexOptions.IgnoreCase);
            int ver;
            return m.Success && int.TryParse(m.Groups[1].Value, out ver) && ver > 0 ? ver : 1;
        }

        private static string ExtraerSha256(string comentario)
        {
            var m = Regex.Match(comentario ?? string.Empty, @"SHA256:\s*([0-9a-fA-F]{64})", RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value.ToLowerInvariant() : string.Empty;
        }

        private static string CalcularSha256(byte[] contenido)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(contenido);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }
    }
}
