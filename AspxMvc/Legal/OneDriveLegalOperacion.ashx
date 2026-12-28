<%@ WebHandler Language="C#" Class="OneDriveLegalOperacion" %>
<%@ Assembly Name="AspxMvc" %>
<%@ Assembly Name="System.Net.Http, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a" %>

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
using System.Web.SessionState;
using AspxMvc.Legal.Datos;

public class OneDriveLegalOperacion : IHttpHandler, IRequiresSessionState
{
    private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromMinutes(3) };
    private const string UsuarioSistema = "__LEGAL_ONEDRIVE__";
    private const string Proveedor = "ONEDRIVE_LEGAL";

    static OneDriveLegalOperacion()
    {
        try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
    }

    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext context)
    {
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        string usuario = context.Session != null
            ? Convert.ToString(context.Session["userName"] ?? context.Session["usuario"] ?? context.Session["userId"] ?? "").Trim()
            : "";

        if (string.IsNullOrEmpty(usuario))
        {
            ResponderJson(context, js, 401, new { ok = false, mensaje = "Sesión expirada. Inicia sesión nuevamente." });
            return;
        }

        string accion = (context.Request["accion"] ?? "").Trim().ToLowerInvariant();
        string bodyJson = null;
        Dictionary<string, object> payload = null;
        if (string.IsNullOrEmpty(accion) && string.Equals(context.Request.HttpMethod, "POST", StringComparison.OrdinalIgnoreCase)
            && (context.Request.ContentType ?? "").IndexOf("application/json", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            using (var sr = new StreamReader(context.Request.InputStream, Encoding.UTF8))
                bodyJson = sr.ReadToEnd();
            if (!string.IsNullOrWhiteSpace(bodyJson))
            {
                payload = js.Deserialize<Dictionary<string, object>>(bodyJson);
                if (payload != null && payload.ContainsKey("accion"))
                    accion = Convert.ToString(payload["accion"] ?? "").Trim().ToLowerInvariant();
            }
        }
        if (string.IsNullOrEmpty(accion)) accion = "listar";

        string raiz = ObtenerCarpetaRaiz();

        try
        {
            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();

                if (accion == "estado")
                {
                    var est = LeerEstado(con);
                    ResponderJson(context, js, 200, new
                    {
                        ok = true,
                        conectado = est.Conectado,
                        correo = est.Correo,
                        nombre = est.Nombre,
                        raiz = raiz
                    });
                    return;
                }

                if (accion == "desconectar")
                {
                    using (var cmd = new SqlCommand("UPDATE dbo.LegalCuentasOAuth SET Activo = 0 WHERE UsuarioLogin = @U AND Proveedor = @P", con))
                    {
                        cmd.Parameters.AddWithValue("@U", UsuarioSistema);
                        cmd.Parameters.AddWithValue("@P", Proveedor);
                        cmd.ExecuteNonQuery();
                    }
                    ResponderJson(context, js, 200, new { ok = true });
                    return;
                }

                string accessToken = ObtenerAccessTokenValido(con);
                if (string.IsNullOrEmpty(accessToken))
                {
                    ResponderJson(context, js, 200, new { ok = true, conectado = false, raiz = raiz, mensaje = "OneDrive Legal no está vinculado todavía." });
                    return;
                }

                if (accion == "listar")
                {
                    string subRuta = NormalizarSubRuta(context.Request["ruta"] ?? "");
                    string q = (context.Request["q"] ?? "").Trim();
                    ListarContenido(context, js, accessToken, raiz, subRuta, q);
                    return;
                }

                if (accion == "descargar")
                {
                    string subRuta = NormalizarSubRuta(context.Request["ruta"] ?? "");
                    if (string.IsNullOrEmpty(subRuta))
                        throw new InvalidOperationException("Ruta de archivo inválida.");
                    bool inline = string.Equals(context.Request["inline"], "1", StringComparison.Ordinal);
                    DescargarArchivo(context, accessToken, raiz, subRuta, inline);
                    return;
                }

                if (accion == "crear_carpeta")
                {
                    string subRuta = NormalizarSubRuta(payload != null && payload.ContainsKey("ruta") ? Convert.ToString(payload["ruta"] ?? "") : (context.Request["ruta"] ?? ""));
                    string nombre = LimpiarNombreSegmento(payload != null && payload.ContainsKey("nombre") ? Convert.ToString(payload["nombre"] ?? "") : (context.Request["nombre"] ?? ""));
                    if (string.IsNullOrEmpty(nombre))
                        throw new InvalidOperationException("Ingresa un nombre válido para la carpeta.");
                    CrearCarpeta(accessToken, raiz, subRuta, nombre);
                    ResponderJson(context, js, 200, new { ok = true });
                    return;
                }

                if (accion == "subir")
                {
                    string subRuta = NormalizarSubRuta(context.Request["ruta"] ?? "");
                    if (context.Request.Files.Count == 0)
                        throw new InvalidOperationException("Selecciona al menos un archivo.");
                    int subidos = 0;
                    for (int i = 0; i < context.Request.Files.Count; i++)
                    {
                        HttpPostedFile f = context.Request.Files[i];
                        if (f == null || f.ContentLength <= 0) continue;
                        string nombreArchivo = LimpiarNombreSegmento(Path.GetFileName(f.FileName));
                        if (string.IsNullOrEmpty(nombreArchivo)) continue;
                        SubirArchivoStream(accessToken, raiz, subRuta, nombreArchivo, f.InputStream, f.ContentLength);
                        subidos++;
                    }
                    ResponderJson(context, js, 200, new { ok = true, subidos = subidos });
                    return;
                }

                ResponderJson(context, js, 400, new { ok = false, mensaje = "Acción no soportada." });
            }
        }
        catch (Exception ex)
        {
            ResponderJson(context, js, 200, new { ok = false, mensaje = ex.Message });
        }
    }

    private static string ObtenerCarpetaRaiz()
    {
        string cfg = (ConfigurationManager.AppSettings["Legal:OneDriveRootFolder"] ?? "LEGAL").Trim().Trim('/');
        return string.IsNullOrEmpty(cfg) ? "LEGAL" : cfg;
    }

    private static string NormalizarSubRuta(string ruta)
    {
        string clean = (ruta ?? "").Replace('\\', '/').Trim().Trim('/');
        if (string.IsNullOrEmpty(clean)) return "";
        var partes = new List<string>();
        foreach (string seg in clean.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string s = seg.Trim();
            if (s == "." || s == "..")
                throw new InvalidOperationException("Ruta no permitida fuera de la carpeta LEGAL.");
            if (s.IndexOfAny(new[] { '?', '#', ':', '*', '"', '<', '>', '|' }) >= 0)
                throw new InvalidOperationException("Caracteres inválidos en la ruta.");
            partes.Add(s);
        }
        return string.Join("/", partes);
    }

    private static string LimpiarNombreSegmento(string nombre)
    {
        string s = (nombre ?? "").Trim();
        if (s == "." || s == "..") return "";
        foreach (char c in new[] { '/', '\\', '?', '#', ':', '*', '"', '<', '>', '|' })
            s = s.Replace(c.ToString(), "");
        return s.Trim();
    }

    private static string ConstruirRutaGraph(string raiz, string subRuta)
    {
        string full = string.IsNullOrEmpty(subRuta) ? raiz : (raiz + "/" + subRuta);
        string[] segs = full.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
        return string.Join("/", segs.Select(Uri.EscapeDataString));
    }

    private static void ListarContenido(HttpContext context, JavaScriptSerializer js, string accessToken, string raiz, string subRuta, string q)
    {
        string pathEnc = ConstruirRutaGraph(raiz, subRuta);
        string url = "https://graph.microsoft.com/v1.0/me/drive/root:/" + pathEnc + ":/children?$top=200&$select=id,name,size,lastModifiedDateTime,folder,file,webUrl";

        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var resp = Http.SendAsync(req).Result;
        string raw = resp.Content.ReadAsStringAsync().Result;

        if (resp.StatusCode == HttpStatusCode.NotFound)
        {
            ResponderJson(context, js, 200, new
            {
                ok = true,
                conectado = true,
                raiz = raiz,
                rutaActual = subRuta,
                noEncontrada = true,
                carpetas = new object[0],
                archivos = new object[0]
            });
            return;
        }
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("Error al consultar OneDrive (" + (int)resp.StatusCode + "): " + ExtraerMensajeGraph(raw));

        var data = js.Deserialize<Dictionary<string, object>>(raw);
        var items = data != null && data.ContainsKey("value") ? (data["value"] as System.Collections.ArrayList) : null;

        var carpetas = new List<Dictionary<string, object>>();
        var archivos = new List<Dictionary<string, object>>();

        if (items != null)
        {
            foreach (var obj in items)
            {
                var it = obj as Dictionary<string, object>;
                if (it == null) continue;
                string nombre = it.ContainsKey("name") ? Convert.ToString(it["name"] ?? "") : "";
                if (!string.IsNullOrEmpty(q) && nombre.IndexOf(q, StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                string rutaItem = string.IsNullOrEmpty(subRuta) ? nombre : (subRuta + "/" + nombre);
                string mod = it.ContainsKey("lastModifiedDateTime") ? FormatearFecha(Convert.ToString(it["lastModifiedDateTime"] ?? "")) : "";
                string webUrl = it.ContainsKey("webUrl") ? Convert.ToString(it["webUrl"] ?? "") : "";
                bool esCarpeta = it.ContainsKey("folder") && it["folder"] != null;

                if (esCarpeta)
                {
                    var folderObj = it["folder"] as Dictionary<string, object>;
                    int childCount = (folderObj != null && folderObj.ContainsKey("childCount")) ? Convert.ToInt32(folderObj["childCount"]) : 0;
                    carpetas.Add(new Dictionary<string, object>
                    {
                        { "nombre", nombre },
                        { "ruta", rutaItem },
                        { "modificado", mod },
                        { "hijos", childCount },
                        { "webUrl", webUrl }
                    });
                }
                else
                {
                    long tam = it.ContainsKey("size") ? Convert.ToInt64(it["size"]) : 0;
                    string ext = Path.GetExtension(nombre).ToLowerInvariant();
                    archivos.Add(new Dictionary<string, object>
                    {
                        { "nombre", nombre },
                        { "ruta", rutaItem },
                        { "modificado", mod },
                        { "tamano", tam },
                        { "tamanoTexto", FormatearTamano(tam) },
                        { "extension", ext },
                        { "webUrl", webUrl }
                    });
                }
            }
        }

        carpetas = carpetas.OrderBy(c => Convert.ToString(c["nombre"]), StringComparer.OrdinalIgnoreCase).ToList();
        archivos = archivos.OrderBy(a => Convert.ToString(a["nombre"]), StringComparer.OrdinalIgnoreCase).ToList();

        ResponderJson(context, js, 200, new
        {
            ok = true,
            conectado = true,
            raiz = raiz,
            rutaActual = subRuta,
            carpetas = carpetas,
            archivos = archivos
        });
    }

    private static void DescargarArchivo(HttpContext context, string accessToken, string raiz, string subRuta, bool inline)
    {
        string pathEnc = ConstruirRutaGraph(raiz, subRuta);
        string url = "https://graph.microsoft.com/v1.0/me/drive/root:/" + pathEnc + ":/content";

        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var resp = Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead).Result;
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("No se pudo descargar el archivo desde OneDrive (" + (int)resp.StatusCode + ").");

        string nombre = Path.GetFileName(subRuta);
        string mime = MimeMapping.GetMimeMapping(nombre);
        context.Response.Clear();
        context.Response.ContentType = string.IsNullOrEmpty(mime) ? "application/octet-stream" : mime;
        string disp = inline ? "inline" : "attachment";
        context.Response.AddHeader("Content-Disposition", disp + "; filename=\"" + nombre.Replace("\"", "") + "\"");
        if (resp.Content.Headers.ContentLength.HasValue)
            context.Response.AddHeader("Content-Length", resp.Content.Headers.ContentLength.Value.ToString());

        using (var s = resp.Content.ReadAsStreamAsync().Result)
        {
            s.CopyTo(context.Response.OutputStream);
        }
        context.Response.Flush();
        context.ApplicationInstance.CompleteRequest();
    }

    private static void CrearCarpeta(string accessToken, string raiz, string subRuta, string nombre)
    {
        string pathEnc = ConstruirRutaGraph(raiz, subRuta);
        string url = "https://graph.microsoft.com/v1.0/me/drive/root:/" + pathEnc + ":/children";
        var js = new JavaScriptSerializer();
        string body = js.Serialize(new Dictionary<string, object>
        {
            { "name", nombre },
            { "folder", new Dictionary<string, object>() },
            { "@microsoft.graph.conflictBehavior", "rename" }
        });

        var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        req.Content = new StringContent(body, Encoding.UTF8, "application/json");
        var resp = Http.SendAsync(req).Result;
        string raw = resp.Content.ReadAsStringAsync().Result;
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("No se pudo crear la carpeta: " + ExtraerMensajeGraph(raw));
    }

    private static void SubirArchivoStream(string accessToken, string raiz, string subRuta, string nombreArchivo, Stream stream, long length)
    {
        string targetSub = string.IsNullOrEmpty(subRuta) ? nombreArchivo : (subRuta + "/" + nombreArchivo);
        string pathEnc = ConstruirRutaGraph(raiz, targetSub);

        if (length <= 4 * 1024 * 1024)
        {
            string url = "https://graph.microsoft.com/v1.0/me/drive/root:/" + pathEnc + ":/content";
            var req = new HttpRequestMessage(HttpMethod.Put, url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            req.Content = new StreamContent(stream);
            req.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            var resp = Http.SendAsync(req).Result;
            string raw = resp.Content.ReadAsStringAsync().Result;
            if (!resp.IsSuccessStatusCode)
                throw new InvalidOperationException("Error al subir archivo a OneDrive: " + ExtraerMensajeGraph(raw));
            return;
        }

        string sessionUrl = "https://graph.microsoft.com/v1.0/me/drive/root:/" + pathEnc + ":/createUploadSession";
        var reqSes = new HttpRequestMessage(HttpMethod.Post, sessionUrl);
        reqSes.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        reqSes.Content = new StringContent("{\"item\":{\"@microsoft.graph.conflictBehavior\":\"replace\"}}", Encoding.UTF8, "application/json");
        var respSes = Http.SendAsync(reqSes).Result;
        string rawSes = respSes.Content.ReadAsStringAsync().Result;
        if (!respSes.IsSuccessStatusCode)
            throw new InvalidOperationException("Error al iniciar carga en OneDrive: " + ExtraerMensajeGraph(rawSes));

        var js = new JavaScriptSerializer();
        var sesDict = js.Deserialize<Dictionary<string, object>>(rawSes);
        string uploadUrl = sesDict != null && sesDict.ContainsKey("uploadUrl") ? Convert.ToString(sesDict["uploadUrl"]) : "";
        if (string.IsNullOrEmpty(uploadUrl))
            throw new InvalidOperationException("OneDrive no devolvió URL de carga.");

        const int chunkSize = 327680 * 10; // 3.2 MB (múltiplo de 320 KiB requerido por Graph)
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
                throw new InvalidOperationException("Error al subir fragmento a OneDrive: " + ExtraerMensajeGraph(errRaw));
            }
            offset += read;
        }
    }

    private class EstadoOAuth { public bool Conectado; public string Correo; public string Nombre; }

    private static EstadoOAuth LeerEstado(SqlConnection con)
    {
        var est = new EstadoOAuth();
        using (var cmd = new SqlCommand(@"
            IF OBJECT_ID('dbo.LegalCuentasOAuth', 'U') IS NOT NULL
                SELECT TOP 1 ISNULL(CorreoVinculado,''), ISNULL(NombreVinculado,''), ISNULL(Activo,0)
                FROM dbo.LegalCuentasOAuth WHERE UsuarioLogin = @U AND Proveedor = @P", con))
        {
            cmd.Parameters.AddWithValue("@U", UsuarioSistema);
            cmd.Parameters.AddWithValue("@P", Proveedor);
            using (var r = cmd.ExecuteReader())
            {
                if (r.Read())
                {
                    est.Correo = r.GetString(0);
                    est.Nombre = r.GetString(1);
                    est.Conectado = r.GetBoolean(2);
                }
            }
        }
        return est;
    }

    private static string ObtenerAccessTokenValido(SqlConnection con)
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

    private static string FormatearFecha(string iso)
    {
        DateTime dt;
        if (DateTime.TryParse(iso, out dt))
            return dt.ToLocalTime().ToString("dd/MM/yyyy HH:mm");
        return iso;
    }

    private static string FormatearTamano(long bytes)
    {
        if (bytes < 1024) return bytes + " B";
        if (bytes < 1048576) return (bytes / 1024.0).ToString("0.0") + " KB";
        if (bytes < 1073741824) return (bytes / 1048576.0).ToString("0.00") + " MB";
        return (bytes / 1073741824.0).ToString("0.00") + " GB";
    }

    private static void ResponderJson(HttpContext context, JavaScriptSerializer js, int status, object obj)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.StatusCode = status;
        context.Response.Write(js.Serialize(obj));
    }
}
