using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Security;

namespace AspxMvc.GestionTributaria
{
    internal static class Cliente360CloudStorage
    {
        internal const string Prefijo = "onedrive:";
        private const string UsuarioSistema = "__LEGAL_ONEDRIVE__";
        private const string Proveedor = "ONEDRIVE_LEGAL";
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };

        static Cliente360CloudStorage()
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
        }

        internal static bool EsReferencia(string ruta)
        {
            return !string.IsNullOrWhiteSpace(ruta)
                && ruta.Trim().StartsWith(Prefijo, StringComparison.OrdinalIgnoreCase);
        }

        internal static string Raiz
        {
            get
            {
                string cfg = (ConfigurationManager.AppSettings["Cliente360:OneDriveRootFolder"] ?? "CLIENTE 360").Trim().Trim('/');
                return string.IsNullOrEmpty(cfg) ? "CLIENTE 360" : cfg;
            }
        }

        internal static bool EstaConectado()
        {
            try
            {
                using (var con = AbrirConexion())
                using (var cmd = new SqlCommand(@"
                    IF OBJECT_ID('dbo.LegalCuentasOAuth', 'U') IS NOT NULL
                        SELECT TOP 1 ISNULL(Activo,0) FROM dbo.LegalCuentasOAuth WHERE UsuarioLogin = @U AND Proveedor = @P", con))
                {
                    cmd.Parameters.AddWithValue("@U", UsuarioSistema);
                    cmd.Parameters.AddWithValue("@P", Proveedor);
                    object val = cmd.ExecuteScalar();
                    return val != null && val != DBNull.Value && Convert.ToBoolean(val);
                }
            }
            catch
            {
                return false;
            }
        }

        internal static string SubirArchivo(int clienteId, string nombreCliente, string origen, string nombreArchivo, Stream stream, long length)
        {
            if (stream == null || length <= 0)
                throw new InvalidOperationException("El archivo está vacío.");

            string token = ObtenerAccessTokenValido();
            if (string.IsNullOrEmpty(token))
                throw new InvalidOperationException("El repositorio en la nube no está vinculado actualmente.");

            string carpetaCliente = ConstruirNombreCarpetaCliente(clienteId, nombreCliente);
            string carpetaOrigen = LimpiarSegmento(string.IsNullOrWhiteSpace(origen) ? "OTROS" : origen.ToUpperInvariant());
            string archivoSeguro = LimpiarSegmento(Path.GetFileName(nombreArchivo));
            if (string.IsNullOrEmpty(archivoSeguro))
                throw new InvalidOperationException("Nombre de archivo inválido.");

            string rutaRelativa = Raiz + "/" + carpetaCliente + "/" + carpetaOrigen + "/" + archivoSeguro;
            string pathEnc = CodificarRuta(rutaRelativa);

            if (length <= 4 * 1024 * 1024)
            {
                string url = "https://graph.microsoft.com/v1.0/me/drive/root:/" + pathEnc + ":/content";
                var req = new HttpRequestMessage(HttpMethod.Put, url);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                req.Content = new StreamContent(stream);
                req.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                var resp = Http.SendAsync(req).Result;
                string raw = resp.Content.ReadAsStringAsync().Result;
                if (!resp.IsSuccessStatusCode)
                    throw new InvalidOperationException("No se pudo guardar el documento en la nube (" + (int)resp.StatusCode + "): " + ExtraerMensajeGraph(raw));
            }
            else
            {
                string sessionUrl = "https://graph.microsoft.com/v1.0/me/drive/root:/" + pathEnc + ":/createUploadSession";
                var reqSes = new HttpRequestMessage(HttpMethod.Post, sessionUrl);
                reqSes.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                reqSes.Content = new StringContent("{\"item\":{\"@microsoft.graph.conflictBehavior\":\"replace\"}}", Encoding.UTF8, "application/json");
                var respSes = Http.SendAsync(reqSes).Result;
                string rawSes = respSes.Content.ReadAsStringAsync().Result;
                if (!respSes.IsSuccessStatusCode)
                    throw new InvalidOperationException("No se pudo iniciar la carga del documento (" + (int)respSes.StatusCode + "): " + ExtraerMensajeGraph(rawSes));

                var js = new JavaScriptSerializer();
                var sesDict = js.Deserialize<Dictionary<string, object>>(rawSes);
                string uploadUrl = sesDict != null && sesDict.ContainsKey("uploadUrl") ? Convert.ToString(sesDict["uploadUrl"]) : "";
                if (string.IsNullOrEmpty(uploadUrl))
                    throw new InvalidOperationException("El repositorio en la nube no devolvió URL de carga.");

                const int chunkSize = 327680 * 10; // 3.2 MB
                byte[] buffer = new byte[chunkSize];
                long offset = 0;
                while (offset < length)
                {
                    int read = stream.Read(buffer, 0, buffer.Length);
                    if (read <= 0) break;
                    long end = offset + read - 1;
                    var chunkReq = new HttpRequestMessage(HttpMethod.Put, uploadUrl);
                    chunkReq.Content = new ByteArrayContent(buffer, 0, read);
                    chunkReq.Content.Headers.ContentRange = new ContentRangeHeaderValue(offset, end, length);
                    var chunkResp = Http.SendAsync(chunkReq).Result;
                    if (!chunkResp.IsSuccessStatusCode)
                    {
                        string errRaw = chunkResp.Content.ReadAsStringAsync().Result;
                        throw new InvalidOperationException("No se pudo completar la carga en la nube: " + ExtraerMensajeGraph(errRaw));
                    }
                    offset += read;
                }
            }

            return Prefijo + rutaRelativa;
        }

        internal static void TransmitirRespuesta(HttpContext context, string referencia, string nombreMostrar, string disposicion)
        {
            string rutaRelativa = ExtraerYValidarRuta(referencia);
            string token = ObtenerAccessTokenValido();
            if (string.IsNullOrEmpty(token))
                throw new InvalidOperationException("El repositorio en la nube no está disponible en este momento.");

            string url = "https://graph.microsoft.com/v1.0/me/drive/root:/" + CodificarRuta(rutaRelativa) + ":/content";
            var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using (var resp = Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead).Result)
            {
                if (resp.StatusCode == HttpStatusCode.NotFound)
                    throw new FileNotFoundException("El documento no se encuentra en el repositorio.");
                if (!resp.IsSuccessStatusCode)
                    throw new InvalidOperationException("No se pudo obtener el documento (" + (int)resp.StatusCode + ").");

                string nombre = string.IsNullOrWhiteSpace(nombreMostrar) ? Path.GetFileName(rutaRelativa) : nombreMostrar;
                string extension = Path.GetExtension(nombre).ToLowerInvariant();
                string tipo = extension == ".pdf" ? "application/pdf"
                    : extension == ".png" ? "image/png"
                    : (extension == ".jpg" || extension == ".jpeg") ? "image/jpeg"
                    : "application/octet-stream";

                context.Response.BufferOutput = false;
                context.Response.ContentType = tipo;
                context.Response.AddHeader("Content-Disposition", disposicion + "; filename=\"documento" +
                    (new[] { ".pdf", ".png", ".jpg", ".jpeg" }.Contains(extension) ? extension : ".bin") +
                    "\"; filename*=UTF-8''" + Uri.EscapeDataString(Path.GetFileName(nombre)));
                if (resp.Content.Headers.ContentLength.HasValue)
                    context.Response.AddHeader("Content-Length", resp.Content.Headers.ContentLength.Value.ToString());

                using (var s = resp.Content.ReadAsStreamAsync().Result)
                {
                    s.CopyTo(context.Response.OutputStream);
                }
                context.Response.Flush();
            }
        }

        internal static void EliminarSiExiste(string referencia)
        {
            if (!EsReferencia(referencia)) return;
            try
            {
                string rutaRelativa = ExtraerYValidarRuta(referencia);
                string token = ObtenerAccessTokenValido();
                if (string.IsNullOrEmpty(token)) return;
                string url = "https://graph.microsoft.com/v1.0/me/drive/root:/" + CodificarRuta(rutaRelativa);
                var req = new HttpRequestMessage(HttpMethod.Delete, url);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                Http.SendAsync(req).Result.Dispose();
            }
            catch { }
        }

        internal static string ConstruirNombreCarpetaCliente(int clienteId, string nombreCliente)
        {
            string nom = LimpiarSegmento(nombreCliente ?? "");
            if (nom.Length > 80) nom = nom.Substring(0, 80).Trim();
            return string.IsNullOrEmpty(nom)
                ? clienteId.ToString()
                : (clienteId + " - " + nom);
        }

        internal static string ObtenerNombreCliente(int clienteId)
        {
            try
            {
                using (var con = AbrirConexion())
                using (var cmd = new SqlCommand("SELECT TOP 1 LTRIM(RTRIM(ISNULL(nombre,''))) FROM dbo.CLIENTES WHERE sec = @Id", con))
                {
                    cmd.Parameters.AddWithValue("@Id", clienteId);
                    object val = cmd.ExecuteScalar();
                    return val == null || val == DBNull.Value ? "" : Convert.ToString(val);
                }
            }
            catch
            {
                return "";
            }
        }

        private static string ExtraerYValidarRuta(string referencia)
        {
            if (!EsReferencia(referencia))
                throw new InvalidOperationException("Referencia documental inválida.");

            string raw = referencia.Trim().Substring(Prefijo.Length).Replace('\\', '/').Trim().Trim('/');
            var partes = raw.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            if (partes.Length < 2)
                throw new InvalidOperationException("Ruta documental incompleta.");

            foreach (string seg in partes)
            {
                if (seg == "." || seg == "..")
                    throw new InvalidOperationException("Ruta documental no permitida.");
            }

            if (!string.Equals(partes[0], Raiz, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Acceso no permitido fuera del repositorio de Cliente 360.");

            return string.Join("/", partes);
        }

        private static string LimpiarSegmento(string nombre)
        {
            string s = (nombre ?? "").Trim();
            if (s == "." || s == "..") return "";
            foreach (char c in new[] { '/', '\\', '?', '#', ':', '*', '"', '<', '>', '|' })
                s = s.Replace(c.ToString(), " ");
            while (s.Contains("  ")) s = s.Replace("  ", " ");
            return s.Trim().TrimEnd('.');
        }

        private static string CodificarRuta(string rutaRelativa)
        {
            return string.Join("/", rutaRelativa.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries).Select(Uri.EscapeDataString));
        }

        private static SqlConnection AbrirConexion()
        {
            var cs = ConfigurationManager.ConnectionStrings["TFacturacionConnectionString1"]
                ?? ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
            var con = new SqlConnection(cs.ConnectionString);
            con.Open();
            return con;
        }

        private static string ObtenerAccessTokenValido()
        {
            using (var con = AbrirConexion())
            {
                string encAccess = "", encRefresh = "";
                DateTime expiraUtc = DateTime.MinValue;
                bool activo = false;

                using (var cmd = new SqlCommand(@"
                    IF OBJECT_ID('dbo.LegalCuentasOAuth', 'U') IS NOT NULL
                        SELECT TOP 1 ISNULL(AccessToken,''), ISNULL(RefreshToken,''), ExpiraUtc, ISNULL(Activo,0)
                        FROM dbo.LegalCuentasOAuth WHERE UsuarioLogin = @U AND Proveedor = @P", con))
                {
                    cmd.Parameters.AddWithValue("@U", UsuarioSistema);
                    cmd.Parameters.AddWithValue("@P", Proveedor);
                    using (var r = cmd.ExecuteReader())
                    {
                        if (r.Read())
                        {
                            encAccess = r.GetString(0);
                            encRefresh = r.GetString(1);
                            expiraUtc = r.IsDBNull(2) ? DateTime.MinValue : r.GetDateTime(2);
                            activo = r.GetBoolean(3);
                        }
                    }
                }

                if (!activo) return "";
                string access = DesprotegerToken(encAccess);
                string refresh = DesprotegerToken(encRefresh);

                if (!string.IsNullOrEmpty(access) && expiraUtc > DateTime.UtcNow.AddMinutes(2))
                    return access;

                if (string.IsNullOrEmpty(refresh)) return access;

                string clientId = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientId"] ?? "").Trim();
                string clientSecret = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientSecret"] ?? "").Trim();
                if (string.IsNullOrEmpty(clientId) || string.IsNullOrEmpty(clientSecret)) return "";

                var form = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    { "client_id", clientId },
                    { "client_secret", clientSecret },
                    { "grant_type", "refresh_token" },
                    { "refresh_token", refresh },
                    { "scope", "openid profile email offline_access User.Read Files.ReadWrite" }
                });

                var resp = Http.PostAsync("https://login.microsoftonline.com/common/oauth2/v2.0/token", form).Result;
                string raw = resp.Content.ReadAsStringAsync().Result;
                if (!resp.IsSuccessStatusCode) return "";

                var js = new JavaScriptSerializer();
                var tok = js.Deserialize<Dictionary<string, object>>(raw);
                string nuevoAccess = tok.ContainsKey("access_token") ? Convert.ToString(tok["access_token"] ?? "") : "";
                string nuevoRefresh = tok.ContainsKey("refresh_token") ? Convert.ToString(tok["refresh_token"] ?? "") : refresh;
                int expiresIn = tok.ContainsKey("expires_in") ? Convert.ToInt32(tok["expires_in"]) : 3600;
                if (string.IsNullOrEmpty(nuevoAccess)) return "";

                using (var upd = new SqlCommand(@"
                    UPDATE dbo.LegalCuentasOAuth
                    SET AccessToken = @A, RefreshToken = @R, ExpiraUtc = @E
                    WHERE UsuarioLogin = @U AND Proveedor = @P", con))
                {
                    upd.Parameters.AddWithValue("@A", ProtegerToken(nuevoAccess));
                    upd.Parameters.AddWithValue("@R", ProtegerToken(nuevoRefresh));
                    upd.Parameters.AddWithValue("@E", DateTime.UtcNow.AddSeconds(Math.Max(60, expiresIn)));
                    upd.Parameters.AddWithValue("@U", UsuarioSistema);
                    upd.Parameters.AddWithValue("@P", Proveedor);
                    upd.ExecuteNonQuery();
                }
                return nuevoAccess;
            }
        }

        private static string ProtegerToken(string plain)
        {
            if (string.IsNullOrEmpty(plain)) return "";
            byte[] prot = MachineKey.Protect(Encoding.UTF8.GetBytes(plain), "Legal.Personal.OAuthToken");
            return "ENC:" + HttpServerUtility.UrlTokenEncode(prot);
        }

        private static string DesprotegerToken(string stored)
        {
            if (string.IsNullOrEmpty(stored)) return "";
            if (!stored.StartsWith("ENC:", StringComparison.Ordinal)) return stored;
            byte[] raw = HttpServerUtility.UrlTokenDecode(stored.Substring(4));
            if (raw == null) return "";
            byte[] plain = MachineKey.Unprotect(raw, "Legal.Personal.OAuthToken");
            return plain != null ? Encoding.UTF8.GetString(plain) : "";
        }

        private static string ExtraerMensajeGraph(string raw)
        {
            try
            {
                var js = new JavaScriptSerializer();
                var d = js.Deserialize<Dictionary<string, object>>(raw);
                if (d != null && d.ContainsKey("error"))
                {
                    var e = d["error"] as Dictionary<string, object>;
                    if (e != null && e.ContainsKey("message")) return Convert.ToString(e["message"]);
                }
            }
            catch { }
            return string.IsNullOrEmpty(raw) ? "Error desconocido" : (raw.Length > 200 ? raw.Substring(0, 200) : raw);
        }

        internal static byte[] DescargarBytes(string referencia)
        {
            string rutaRelativa = ExtraerYValidarRuta(referencia);
            string token = ObtenerAccessTokenValido();
            if (string.IsNullOrEmpty(token))
                throw new InvalidOperationException("El repositorio en la nube no está disponible en este momento.");

            string url = "https://graph.microsoft.com/v1.0/me/drive/root:/" + CodificarRuta(rutaRelativa) + ":/content";
            using (var req = new HttpRequestMessage(HttpMethod.Get, url))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using (var resp = Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead).Result)
                {
                    if (resp.StatusCode == HttpStatusCode.NotFound)
                        throw new FileNotFoundException("El documento no se encuentra en el repositorio.");
                    if (!resp.IsSuccessStatusCode)
                        throw new InvalidOperationException("No se pudo obtener el documento (" + (int)resp.StatusCode + ").");

                    using (var s = resp.Content.ReadAsStreamAsync().Result)
                    using (var ms = new MemoryStream())
                    {
                        s.CopyTo(ms);
                        return ms.ToArray();
                    }
                }
            }
        }
    }
}
