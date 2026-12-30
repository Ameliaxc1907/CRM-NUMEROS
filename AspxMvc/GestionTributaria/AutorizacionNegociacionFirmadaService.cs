using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Hosting;

namespace AspxMvc.GestionTributaria
{
    public class AutorizacionFirmadaInfoDto
    {
        public int AtencionId { get; set; }
        public int ClienteId { get; set; }
        public int VentaId { get; set; }
        public int ServicioId { get; set; }
        public string ArchivoNombre { get; set; }
        public string ArchivoRuta { get; set; }
        public DateTime FechaCarga { get; set; }
        public int TamanoOriginalBytes { get; set; }
        public int TamanoBytes { get; set; }
        public bool FueOptimizado { get; set; }
        public bool ContieneFirmaDigital { get; set; }
    }

    public static class AutorizacionNegociacionFirmadaService
    {
        public const int TamanoMaximoBytes = 10 * 1024 * 1024;
        private const string TipoAtencionCliente360 = "Actividad automática";
        private const string PrefijoComentario = "Acción automática: Autorización firmada - Negociación con Números.";
        private const string CarpetaVirtual = "~/Uploads/Xperticia360";

        private static string CadenaConexion
        {
            get
            {
                var cfg = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
                return cfg == null ? null : cfg.ConnectionString;
            }
        }

        public static bool EsServicioObligatorioAutorizacionFirmada(int servicioId)
        {
            return servicioId == 66 || servicioId == 67;
        }

        public static void ValidarPdfFirmado(string nombreArchivo, byte[] contenido)
        {
            if (string.IsNullOrWhiteSpace(nombreArchivo))
                throw new InvalidOperationException("Seleccione un archivo PDF válido.");

            if (nombreArchivo.Contains("..") || nombreArchivo.Contains("/") || nombreArchivo.Contains("\\"))
            {
                string limpio = Path.GetFileName(nombreArchivo);
                if (string.IsNullOrWhiteSpace(limpio) || limpio.Contains(".."))
                    throw new InvalidOperationException("El nombre del archivo contiene caracteres o rutas no permitidas.");
            }

            if (contenido == null || contenido.Length == 0)
                throw new InvalidOperationException("El archivo seleccionado está vacío.");

            if (contenido.Length > TamanoMaximoBytes)
                throw new InvalidOperationException("El archivo excede el tamaño máximo permitido de 10 MB.");

            DevolucionDocumentalService.ValidarArchivo(Path.GetFileName(nombreArchivo), contenido);

            int tailLength = Math.Min(contenido.Length, 2048);
            string tail = Encoding.ASCII.GetString(contenido, contenido.Length - tailLength, tailLength);
            if (tail.IndexOf("%%EOF", StringComparison.Ordinal) < 0)
                throw new InvalidOperationException("El archivo PDF parece estar dañado o incompleto (no contiene estructura de cierre válida).");
        }

        public static bool TieneFirmaDigital(byte[] contenido)
        {
            if (contenido == null || contenido.Length == 0)
                return false;

            string raw = Encoding.GetEncoding(28591).GetString(contenido);
            if (Regex.IsMatch(raw, @"/Type\s*/Sig\b", RegexOptions.CultureInvariant))
                return true;
            if (raw.IndexOf("/adbe.pkcs7", StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("/ETSI.CAdES", StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (raw.IndexOf("/ByteRange", StringComparison.Ordinal) >= 0 &&
                raw.IndexOf("/SigFlags", StringComparison.Ordinal) >= 0)
                return true;

            return false;
        }

        public static byte[] OptimizarPdfSiEsSeguro(byte[] contenido, out bool optimizado, out bool tieneFirmaDigital)
        {
            optimizado = false;
            tieneFirmaDigital = TieneFirmaDigital(contenido);
            if (tieneFirmaDigital || contenido == null || contenido.Length < 256)
                return contenido;

            try
            {
                Encoding latin1 = Encoding.GetEncoding(28591);
                string raw = latin1.GetString(contenido);

                // No tocar PDFs encriptados ni con streams de objetos/xref comprimidos (PDF 1.5+ ObjStm/XRef)
                if (raw.IndexOf("/Encrypt", StringComparison.Ordinal) >= 0 ||
                    raw.IndexOf("/ObjStm", StringComparison.Ordinal) >= 0 ||
                    Regex.IsMatch(raw, @"/Type\s*/XRef\b", RegexOptions.CultureInvariant))
                    return contenido;

                int headerEnd = raw.IndexOf('\n');
                if (headerEnd < 0) return contenido;
                string header = raw.Substring(0, headerEnd + 1);
                if (!header.StartsWith("%PDF-", StringComparison.Ordinal))
                    return contenido;

                // Preservar comentario binario si existe en la segunda línea
                int posActual = headerEnd + 1;
                if (posActual < raw.Length && raw[posActual] == '%')
                {
                    int nl2 = raw.IndexOf('\n', posActual);
                    if (nl2 > posActual)
                    {
                        header = raw.Substring(0, nl2 + 1);
                        posActual = nl2 + 1;
                    }
                }

                var objMatches = Regex.Matches(raw, @"(?s)(\d+)\s+(\d+)\s+obj\b(.*?)\bendobj", RegexOptions.CultureInvariant);
                if (objMatches.Count == 0)
                    return contenido;

                var trailerMatch = Regex.Match(raw, @"(?s)trailer\s*<<(.*?)>>\s*startxref", RegexOptions.CultureInvariant);
                if (!trailerMatch.Success)
                    return contenido;

                string trailerDict = trailerMatch.Groups[1].Value;
                trailerDict = Regex.Replace(trailerDict, @"/Prev\s+\d+", string.Empty);

                var objetosReconstruidos = new SortedDictionary<int, Tuple<int, byte[]>>();
                bool alMenosUnStreamComprimido = false;

                foreach (Match m in objMatches)
                {
                    int objNum = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
                    int genNum = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
                    string objBody = m.Groups[3].Value;
                    int objBodyStartInRaw = m.Groups[3].Index;

                    var streamMatch = Regex.Match(objBody, @"(?s)^(.*?<<.*?>>\s*)stream(\r?\n)", RegexOptions.CultureInvariant);
                    if (streamMatch.Success)
                    {
                        string dictPart = streamMatch.Groups[1].Value;
                        int endstreamIdx = objBody.LastIndexOf("endstream", StringComparison.Ordinal);
                        if (endstreamIdx > streamMatch.Length &&
                            dictPart.IndexOf("/Filter", StringComparison.Ordinal) < 0 &&
                            Regex.IsMatch(dictPart, @"/Length\s+\d+\b", RegexOptions.CultureInvariant))
                        {
                            int streamDataStart = objBodyStartInRaw + streamMatch.Length;
                            int streamDataEnd = objBodyStartInRaw + endstreamIdx;
                            // Quitar salto de línea previo a endstream si existe
                            if (streamDataEnd > streamDataStart && contenido[streamDataEnd - 1] == '\n')
                            {
                                streamDataEnd--;
                                if (streamDataEnd > streamDataStart && contenido[streamDataEnd - 1] == '\r')
                                    streamDataEnd--;
                            }

                            int rawStreamLen = streamDataEnd - streamDataStart;
                            if (rawStreamLen > 64)
                            {
                                byte[] zlibBytes = ComprimirZlib(contenido, streamDataStart, rawStreamLen);
                                if (zlibBytes.Length + 24 < rawStreamLen)
                                {
                                    string nuevoDict = Regex.Replace(dictPart, @"/Length\s+\d+\b", "/Length " + zlibBytes.Length.ToString(CultureInfo.InvariantCulture));
                                    int insertIdx = nuevoDict.LastIndexOf(">>", StringComparison.Ordinal);
                                    if (insertIdx > 0)
                                    {
                                        nuevoDict = nuevoDict.Substring(0, insertIdx) + " /Filter /FlateDecode >>\n";
                                        using (var msObj = new MemoryStream())
                                        {
                                            byte[] bPre = latin1.GetBytes(nuevoDict + "stream\n");
                                            byte[] bPost = latin1.GetBytes("\nendstream\n");
                                            msObj.Write(bPre, 0, bPre.Length);
                                            msObj.Write(zlibBytes, 0, zlibBytes.Length);
                                            msObj.Write(bPost, 0, bPost.Length);
                                            objetosReconstruidos[objNum] = Tuple.Create(genNum, msObj.ToArray());
                                            alMenosUnStreamComprimido = true;
                                            continue;
                                        }
                                    }
                                }
                            }
                        }
                    }

                    byte[] originalBodyBytes = new byte[m.Groups[3].Length];
                    Buffer.BlockCopy(contenido, m.Groups[3].Index, originalBodyBytes, 0, originalBodyBytes.Length);
                    objetosReconstruidos[objNum] = Tuple.Create(genNum, originalBodyBytes);
                }

                if (!alMenosUnStreamComprimido)
                    return contenido;

                using (var msOut = new MemoryStream())
                {
                    byte[] hBytes = latin1.GetBytes(header);
                    msOut.Write(hBytes, 0, hBytes.Length);

                    int maxObj = 0;
                    foreach (int k in objetosReconstruidos.Keys)
                        if (k > maxObj) maxObj = k;

                    var offsets = new long[maxObj + 1];
                    foreach (var kv in objetosReconstruidos)
                    {
                        offsets[kv.Key] = msOut.Position;
                        byte[] pre = latin1.GetBytes(kv.Key.ToString(CultureInfo.InvariantCulture) + " " + kv.Value.Item1.ToString(CultureInfo.InvariantCulture) + " obj");
                        byte[] post = latin1.GetBytes("\nendobj\n");
                        msOut.Write(pre, 0, pre.Length);
                        msOut.Write(kv.Value.Item2, 0, kv.Value.Item2.Length);
                        msOut.Write(post, 0, post.Length);
                    }

                    long xrefPos = msOut.Position;
                    var sbXref = new StringBuilder();
                    sbXref.Append("xref\n");
                    sbXref.Append("0 ").Append((maxObj + 1).ToString(CultureInfo.InvariantCulture)).Append("\n");
                    sbXref.Append("0000000000 65535 f \n");
                    for (int i = 1; i <= maxObj; i++)
                    {
                        if (objetosReconstruidos.ContainsKey(i))
                            sbXref.Append(offsets[i].ToString("0000000000", CultureInfo.InvariantCulture)).Append(" ")
                                  .Append(objetosReconstruidos[i].Item1.ToString("00000", CultureInfo.InvariantCulture)).Append(" n \n");
                        else
                            sbXref.Append("0000000000 65535 f \n");
                    }

                    string newTrailer = Regex.Replace(trailerDict, @"/Size\s+\d+", "/Size " + (maxObj + 1).ToString(CultureInfo.InvariantCulture));
                    sbXref.Append("trailer\n<<").Append(newTrailer).Append(">>\nstartxref\n")
                          .Append(xrefPos.ToString(CultureInfo.InvariantCulture)).Append("\n%%EOF\n");

                    byte[] xrefBytes = latin1.GetBytes(sbXref.ToString());
                    msOut.Write(xrefBytes, 0, xrefBytes.Length);

                    byte[] resultado = msOut.ToArray();
                    if (resultado.Length < contenido.Length)
                    {
                        optimizado = true;
                        return resultado;
                    }
                }
            }
            catch
            {
                // Ante cualquier estructura PDF atípica, priorizar siempre la conservación del documento original.
            }

            return contenido;
        }

        private static byte[] ComprimirZlib(byte[] data, int offset, int count)
        {
            using (var ms = new MemoryStream())
            {
                ms.WriteByte(0x78);
                ms.WriteByte(0x9C);
                using (var ds = new DeflateStream(ms, CompressionLevel.Optimal, true))
                {
                    ds.Write(data, offset, count);
                }

                uint s1 = 1;
                uint s2 = 0;
                const uint mod = 65521;
                for (int i = 0; i < count; i++)
                {
                    s1 = (s1 + data[offset + i]) % mod;
                    s2 = (s2 + s1) % mod;
                }
                uint adler = (s2 << 16) | s1;
                ms.WriteByte((byte)((adler >> 24) & 0xFF));
                ms.WriteByte((byte)((adler >> 16) & 0xFF));
                ms.WriteByte((byte)((adler >> 8) & 0xFF));
                ms.WriteByte((byte)(adler & 0xFF));
                return ms.ToArray();
            }
        }

        private static void ValidarClienteYServicio(SqlConnection cn, SqlTransaction tx, int clienteId, int ventaId, int servicioId, out string referencia)
        {
            if (clienteId <= 0)
                throw new InvalidOperationException("Seleccione un cliente antes de subir la autorización firmada.");

            if (ventaId > 0)
            {
                using (var cmd = new SqlCommand(@"
                    SELECT s.idCliente, s.idServicio, ISNULL(s.proceso, '') AS Proceso, ISNULL(s.NumCotizacion, '') AS Cotizacion
                    FROM dbo.GTCLIENTESSERVICIOS s
                    WHERE s.sec = @ventaId", cn, tx))
                {
                    cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read())
                            throw new InvalidOperationException("No se encontró la venta #" + ventaId + " en el sistema.");

                        int clienteVenta = rd["idCliente"] == DBNull.Value ? 0 : Convert.ToInt32(rd["idCliente"]);
                        int servicioVenta = rd["idServicio"] == DBNull.Value ? 0 : Convert.ToInt32(rd["idServicio"]);
                        if (clienteVenta <= 0 || clienteVenta != clienteId)
                            throw new InvalidOperationException("El cliente seleccionado no coincide con el cliente asociado a la venta.");

                        if (servicioId <= 0) servicioId = servicioVenta;
                        string proceso = Convert.ToString(rd["Proceso"]);
                        string cotizacion = Convert.ToString(rd["Cotizacion"]);
                        string infoExtra = !string.IsNullOrWhiteSpace(cotizacion) ? "Cotización " + cotizacion + ". " : string.Empty;
                        if (!string.IsNullOrWhiteSpace(proceso))
                            infoExtra += "Proceso: " + proceso + ". ";
                        referencia = "Servicio #" + servicioId + ". Venta #" + ventaId + ". " + infoExtra;
                    }
                }
            }
            else
            {
                using (var cmdCli = new SqlCommand("SELECT COUNT(1) FROM dbo.CLIENTES WHERE codCliente = @clienteId", cn, tx))
                {
                    cmdCli.Parameters.Add("@clienteId", SqlDbType.Int).Value = clienteId;
                    if (Convert.ToInt32(cmdCli.ExecuteScalar()) == 0)
                        throw new InvalidOperationException("El cliente seleccionado no existe en el sistema.");
                }
                referencia = "Servicio #" + servicioId + ". Pendiente de registro de venta.";
            }

            if (!OrdenesDevolucionesService.EsServicioReclamoId(servicioId))
                throw new InvalidOperationException("La carga de autorización firmada solo aplica para los servicios habilitados (66 y 67).");
        }

        public static AutorizacionFirmadaInfoDto ObtenerRespaldoExistente(int ventaId)
        {
            if (ventaId <= 0 || string.IsNullOrWhiteSpace(CadenaConexion))
                return null;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                int clienteId = 0;
                using (var cmdVenta = new SqlCommand("SELECT idCliente FROM dbo.GTCLIENTESSERVICIOS WHERE sec = @ventaId", cn))
                {
                    cmdVenta.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                    object val = cmdVenta.ExecuteScalar();
                    if (val != null && val != DBNull.Value)
                        clienteId = Convert.ToInt32(val);
                }

                if (clienteId <= 0)
                    return null;

                return BuscarRespaldoEnCliente360(cn, null, clienteId, ventaId, 0);
            }
        }

        public static AutorizacionFirmadaInfoDto ObtenerRespaldoParaClienteVenta(int clienteId, int ventaId, int atencionIdPreferido = 0, string carpetaFisicaOverride = null)
        {
            if (clienteId <= 0 || string.IsNullOrWhiteSpace(CadenaConexion))
                return null;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                var dto = BuscarRespaldoEnCliente360(cn, null, clienteId, ventaId, atencionIdPreferido);
                if (dto == null)
                    return null;

                if (!AspxMvc.Clases.OneDriveStorageService.EsReferencia(dto.ArchivoRuta))
                {
                    string rutaFisica = ResolverRutaFisica(dto.ArchivoRuta, carpetaFisicaOverride);
                    if (string.IsNullOrEmpty(rutaFisica) || !File.Exists(rutaFisica))
                        return null;
                }

                return dto;
            }
        }

        private static string ResolverRutaFisica(string rutaVirtual, string carpetaFisicaOverride)
        {
            if (string.IsNullOrWhiteSpace(rutaVirtual))
                return null;

            string nombre = Path.GetFileName(rutaVirtual.Replace("~/", "").Replace('/', Path.DirectorySeparatorChar));
            if (!string.IsNullOrWhiteSpace(carpetaFisicaOverride))
                return Path.Combine(carpetaFisicaOverride, nombre);

            string mapped = HostingEnvironment.MapPath(rutaVirtual);
            if (!string.IsNullOrEmpty(mapped))
                return mapped;

            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uploads", "Xperticia360", nombre);
        }

        private static AutorizacionFirmadaInfoDto BuscarRespaldoEnCliente360(SqlConnection cn, SqlTransaction tx, int clienteId, int ventaId, int atencionIdPreferido)
        {
            if (atencionIdPreferido > 0)
            {
                using (var cmdId = new SqlCommand(@"
                    IF OBJECT_ID('dbo.Xperticia360Atencion', 'U') IS NOT NULL
                    SELECT TOP 1 Id, ClienteId, ArchivoNombre, ArchivoRuta, FechaAtencion, ISNULL(ArchivoTamanoBytes, 0) AS Tamano
                    FROM dbo.Xperticia360Atencion
                    WHERE Id = @id
                      AND ClienteId = @clienteId
                      AND TipoAtencion = @tipo
                      AND Comentario LIKE N'%Autorización firmada - Negociación con Números.%'
                      AND ArchivoRuta IS NOT NULL AND ArchivoRuta <> '';", cn, tx))
                {
                    cmdId.Parameters.Add("@id", SqlDbType.Int).Value = atencionIdPreferido;
                    cmdId.Parameters.Add("@clienteId", SqlDbType.Int).Value = clienteId;
                    cmdId.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionCliente360;

                    using (var rd = cmdId.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            return new AutorizacionFirmadaInfoDto
                            {
                                AtencionId = Convert.ToInt32(rd["Id"]),
                                ClienteId = Convert.ToInt32(rd["ClienteId"]),
                                VentaId = ventaId,
                                ArchivoNombre = Convert.ToString(rd["ArchivoNombre"]),
                                ArchivoRuta = Convert.ToString(rd["ArchivoRuta"]),
                                FechaCarga = Convert.ToDateTime(rd["FechaAtencion"]),
                                TamanoBytes = Convert.ToInt32(rd["Tamano"])
                            };
                        }
                    }
                }
            }

            if (ventaId <= 0)
                return null;

            string patronVenta = "%Autorización firmada - Negociación con Números.%Venta #" + ventaId + ".%";
            using (var cmd = new SqlCommand(@"
                IF OBJECT_ID('dbo.Xperticia360Atencion', 'U') IS NOT NULL
                SELECT TOP 1 Id, ClienteId, ArchivoNombre, ArchivoRuta, FechaAtencion, ISNULL(ArchivoTamanoBytes, 0) AS Tamano
                FROM dbo.Xperticia360Atencion
                WHERE ClienteId = @clienteId
                  AND TipoAtencion = @tipo
                  AND Comentario LIKE @patron
                  AND ArchivoRuta IS NOT NULL AND ArchivoRuta <> ''
                ORDER BY Id DESC;", cn, tx))
            {
                cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = clienteId;
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionCliente360;
                cmd.Parameters.Add("@patron", SqlDbType.NVarChar, 300).Value = patronVenta;

                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read())
                        return null;

                    return new AutorizacionFirmadaInfoDto
                    {
                        AtencionId = Convert.ToInt32(rd["Id"]),
                        ClienteId = Convert.ToInt32(rd["ClienteId"]),
                        VentaId = ventaId,
                        ArchivoNombre = Convert.ToString(rd["ArchivoNombre"]),
                        ArchivoRuta = Convert.ToString(rd["ArchivoRuta"]),
                        FechaCarga = Convert.ToDateTime(rd["FechaAtencion"]),
                        TamanoBytes = Convert.ToInt32(rd["Tamano"])
                    };
                }
            }
        }

        public static AutorizacionFirmadaInfoDto GuardarAutorizacionFirmada(
            int clienteId,
            int ventaId,
            int servicioId,
            int usuarioId,
            string nombreArchivo,
            byte[] contenido,
            int atencionIdExistente = 0,
            string carpetaFisicaOverride = null)
        {
            ValidarPdfFirmado(nombreArchivo, contenido);

            int tamanoOriginal = contenido.Length;
            bool fueOptimizado;
            bool tieneFirmaDigital;
            byte[] bytesFinales = OptimizarPdfSiEsSeguro(contenido, out fueOptimizado, out tieneFirmaDigital);

            string nombreOriginalSeguro = Path.GetFileName(nombreArchivo.Trim());
            foreach (char c in Path.GetInvalidFileNameChars())
                nombreOriginalSeguro = nombreOriginalSeguro.Replace(c.ToString(), "");
            if (string.IsNullOrWhiteSpace(nombreOriginalSeguro))
                nombreOriginalSeguro = "Autorizacion_Firmada.pdf";
            if (nombreOriginalSeguro.Length > 250)
                nombreOriginalSeguro = nombreOriginalSeguro.Substring(0, 246) + ".pdf";

            string nombreFisico = Guid.NewGuid().ToString("N") + ".pdf";
            string rutaFisica = null;
            string rutaVirtual = null;
            bool usarDiscoOverride = !string.IsNullOrWhiteSpace(carpetaFisicaOverride);
            if (usarDiscoOverride)
            {
                if (!Directory.Exists(carpetaFisicaOverride))
                    Directory.CreateDirectory(carpetaFisicaOverride);
                rutaFisica = Path.Combine(carpetaFisicaOverride, nombreFisico);
                rutaVirtual = CarpetaVirtual + "/" + nombreFisico;
            }
            bool archivoEscrito = false;

            try
            {
                using (var cn = new SqlConnection(CadenaConexion))
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                    {
                        string referencia;
                        ValidarClienteYServicio(cn, tx, clienteId, ventaId, servicioId, out referencia);

                        var existente = BuscarRespaldoEnCliente360(cn, tx, clienteId, ventaId, atencionIdExistente);
                        if (existente != null)
                        {
                            bool existeArchivo = AspxMvc.Clases.OneDriveStorageService.EsReferencia(existente.ArchivoRuta);
                            if (!existeArchivo)
                            {
                                string rutaExistente = ResolverRutaFisica(existente.ArchivoRuta, carpetaFisicaOverride);
                                existeArchivo = !string.IsNullOrEmpty(rutaExistente) && File.Exists(rutaExistente);
                            }
                            if (existeArchivo)
                                throw new InvalidOperationException("Ya existe una autorización firmada registrada para este trámite (" + existente.ArchivoNombre + ").");
                        }

                        if (usarDiscoOverride)
                        {
                            File.WriteAllBytes(rutaFisica, bytesFinales);
                        }
                        else
                        {
                            rutaVirtual = AspxMvc.Clases.OneDriveStorageService.SubirBytesCliente(clienteId, "CONTRATOS", nombreFisico, bytesFinales);
                        }
                        archivoEscrito = true;

                        string comentario = (PrefijoComentario + " " + referencia + " Archivo: " + nombreOriginalSeguro).Trim();
                        if (comentario.Length > 2000)
                            comentario = comentario.Substring(0, 2000);

                        int nuevoId;
                        using (var cmd = new SqlCommand(@"
                            IF OBJECT_ID('dbo.Xperticia360Atencion', 'U') IS NULL
                                THROW 50001, 'La tabla Xperticia360Atencion no está configurada.', 1;

                            INSERT INTO dbo.Xperticia360Atencion
                                (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Estado, Comentario, ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes)
                            VALUES
                                (@clienteId, @usuarioId, GETDATE(), @tipo, 'RESUELTO', @comentario, @archivoNombre, @archivoRuta, 'application/pdf', @tamano);
                            SELECT SCOPE_IDENTITY();", cn, tx))
                        {
                            cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = clienteId;
                            cmd.Parameters.Add("@usuarioId", SqlDbType.Int).Value = Math.Max(0, usuarioId);
                            cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionCliente360;
                            cmd.Parameters.Add("@comentario", SqlDbType.NVarChar, 2000).Value = comentario;
                            cmd.Parameters.Add("@archivoNombre", SqlDbType.NVarChar, 260).Value = nombreOriginalSeguro;
                            cmd.Parameters.Add("@archivoRuta", SqlDbType.NVarChar, 500).Value = rutaVirtual;
                            cmd.Parameters.Add("@tamano", SqlDbType.Int).Value = bytesFinales.Length;

                            nuevoId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        tx.Commit();

                        return new AutorizacionFirmadaInfoDto
                        {
                            AtencionId = nuevoId,
                            ClienteId = clienteId,
                            VentaId = ventaId,
                            ServicioId = servicioId,
                            ArchivoNombre = nombreOriginalSeguro,
                            ArchivoRuta = rutaVirtual,
                            FechaCarga = DateTime.Now,
                            TamanoOriginalBytes = tamanoOriginal,
                            TamanoBytes = bytesFinales.Length,
                            FueOptimizado = fueOptimizado,
                            ContieneFirmaDigital = tieneFirmaDigital
                        };
                    }
                }
            }
            catch
            {
                if (archivoEscrito)
                {
                    if (AspxMvc.Clases.OneDriveStorageService.EsReferencia(rutaVirtual))
                        AspxMvc.Clases.OneDriveStorageService.EliminarSiExiste(rutaVirtual);
                    else if (!string.IsNullOrEmpty(rutaFisica) && File.Exists(rutaFisica))
                        try { File.Delete(rutaFisica); } catch { }
                }
                throw;
            }
        }

        public static void VincularAutorizacionConVenta(SqlConnection cn, SqlTransaction tx, int atencionId, int clienteId, int ventaId)
        {
            if (atencionId <= 0 || clienteId <= 0 || ventaId <= 0)
                return;

            using (var cmd = new SqlCommand(@"
                IF OBJECT_ID('dbo.Xperticia360Atencion', 'U') IS NOT NULL
                UPDATE dbo.Xperticia360Atencion
                SET Comentario = CASE
                    WHEN Comentario LIKE N'%Pendiente de registro de venta.%'
                        THEN LEFT(REPLACE(Comentario, N'Pendiente de registro de venta.', N'Venta #' + CAST(@ventaId AS NVARCHAR(20)) + N'.'), 2000)
                    WHEN Comentario NOT LIKE N'%Venta #' + CAST(@ventaId AS NVARCHAR(20)) + N'.%'
                        THEN LEFT(Comentario + N' Venta #' + CAST(@ventaId AS NVARCHAR(20)) + N'.', 2000)
                    ELSE Comentario
                END
                WHERE Id = @id
                  AND ClienteId = @clienteId
                  AND TipoAtencion = @tipo;", cn, tx))
            {
                cmd.Parameters.Add("@id", SqlDbType.Int).Value = atencionId;
                cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = clienteId;
                cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionCliente360;
                cmd.ExecuteNonQuery();
            }
        }
    }
}
