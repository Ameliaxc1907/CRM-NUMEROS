<%@ WebHandler Language="C#" Class="CarpetasCompartidasOperacion" %>

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using AspxMvc.Legal.Datos;

public class CarpetasCompartidasOperacion : IHttpHandler, IRequiresSessionState
{
    private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

    private static readonly HashSet<string> ExtensionesBloqueadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".bat", ".cmd", ".com", ".ps1", ".vbs", ".vbe", ".js", ".jse",
        ".msi", ".msp", ".dll", ".scr", ".pif", ".hta", ".cpl",
        ".aspx", ".ashx", ".asmx", ".ascx", ".cs", ".vb", ".config", ".php", ".sh"
    };

    private static readonly Dictionary<string, string> MimeTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { ".pdf", "application/pdf" },
        { ".png", "image/png" },
        { ".jpg", "image/jpeg" },
        { ".jpeg", "image/jpeg" },
        { ".gif", "image/gif" },
        { ".webp", "image/webp" },
        { ".txt", "text/plain; charset=utf-8" },
        { ".csv", "text/csv; charset=utf-8" },
        { ".doc", "application/msword" },
        { ".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" },
        { ".xls", "application/vnd.ms-excel" },
        { ".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" },
        { ".ppt", "application/vnd.ms-powerpoint" },
        { ".pptx", "application/vnd.openxmlformats-officedocument.presentationml.presentation" },
        { ".zip", "application/zip" }
    };

    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext context)
    {
        string accion = (context.Request["accion"] ?? string.Empty).Trim().ToLowerInvariant();
        try
        {
            bool esTokenSync = ValidarTokenSync(context);
            bool esSesion = TieneSesionValida(context);

            if (!esTokenSync && !esSesion)
            {
                context.Response.StatusCode = 401;
                EscribirJson(context, new { ok = false, mensaje = "Sesión no autorizada." });
                return;
            }

            string raiz = ObtenerRaiz(context);

            if (context.Request.HttpMethod == "GET")
            {
                if (accion == "descargar" || accion == "sync_descargar")
                {
                    DescargarArchivo(context, raiz);
                    return;
                }
                if (accion == "sync_manifest")
                {
                    if (!esTokenSync && !esSesion)
                    {
                        context.Response.StatusCode = 401;
                        EscribirJson(context, new { ok = false, mensaje = "Token de sincronización inválido." });
                        return;
                    }
                    EscribirJson(context, ConstruirManifest(raiz));
                    return;
                }
                if (accion == "listar_por_asunto")
                {
                    int expId = 0;
                    int.TryParse(context.Request["expedienteId"], out expId);
                    EscribirJson(context, ListarPorAsunto(raiz, expId));
                    return;
                }
                if (accion == "buscar_carpetas")
                {
                    string q = context.Request["q"] ?? string.Empty;
                    string cliente = context.Request["cliente"] ?? string.Empty;
                    EscribirJson(context, BuscarCarpetas(raiz, q, cliente));
                    return;
                }
                if (string.IsNullOrEmpty(accion) || accion == "listar")
                {
                    string ruta = context.Request["ruta"] ?? string.Empty;
                    EscribirJson(context, ListarDirectorio(raiz, ruta));
                    return;
                }
            }

            if (context.Request.HttpMethod == "POST")
            {
                if (accion == "subir")
                {
                    SubirArchivos(context, raiz);
                    return;
                }
                if (accion == "sync_subir")
                {
                    SyncSubirArchivo(context, raiz);
                    return;
                }

                Dictionary<string, object> payload = LeerPayload(context, ref accion);

                if (accion == "crear_carpeta" || accion == "sync_carpeta")
                {
                    string rutaBase = Str(payload, "ruta");
                    string nombre = LimpiarNombre(Str(payload, "nombre"));
                    if (string.IsNullOrEmpty(nombre) && accion == "sync_carpeta")
                    {
                        string rel = Str(payload, "rutaRelativa");
                        string dest = ResolverRutaSegura(raiz, rel);
                        Directory.CreateDirectory(dest);
                        EscribirJson(context, new { ok = true });
                        return;
                    }
                    if (string.IsNullOrEmpty(nombre))
                        throw new InvalidOperationException("El nombre de la carpeta es obligatorio.");

                    string carpetaDestino = Path.Combine(ResolverRutaSegura(raiz, rutaBase), nombre);
                    if (!carpetaDestino.StartsWith(raiz, StringComparison.OrdinalIgnoreCase))
                        throw new UnauthorizedAccessException("Ruta no permitida.");
                    Directory.CreateDirectory(carpetaDestino);
                    EscribirJson(context, new { ok = true });
                    return;
                }

                if (accion == "renombrar")
                {
                    string rutaItem = Str(payload, "ruta");
                    string nuevoNombre = LimpiarNombre(Str(payload, "nuevoNombre"));
                    if (string.IsNullOrEmpty(nuevoNombre))
                        throw new InvalidOperationException("El nuevo nombre es obligatorio.");

                    string origen = ResolverRutaSegura(raiz, rutaItem);
                    if (string.Equals(origen.TrimEnd('\\'), raiz.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("No se puede renombrar la carpeta raíz.");

                    string padre = Path.GetDirectoryName(origen);
                    string destino = Path.Combine(padre, nuevoNombre);
                    if (!destino.StartsWith(raiz, StringComparison.OrdinalIgnoreCase))
                        throw new UnauthorizedAccessException("Ruta no permitida.");

                    if (Directory.Exists(origen))
                    {
                        if (Directory.Exists(destino)) throw new InvalidOperationException("Ya existe una carpeta con ese nombre.");
                        Directory.Move(origen, destino);
                    }
                    else if (File.Exists(origen))
                    {
                        string ext = Path.GetExtension(destino);
                        if (ExtensionesBloqueadas.Contains(ext))
                            throw new InvalidOperationException("Extensión de archivo no permitida.");
                        if (File.Exists(destino)) throw new InvalidOperationException("Ya existe un archivo con ese nombre.");
                        File.Move(origen, destino);
                    }
                    else
                    {
                        throw new FileNotFoundException("El elemento indicado no existe.");
                    }

                    EscribirJson(context, new { ok = true });
                    return;
                }

                if (accion == "vincular_asunto")
                {
                    int expId = IntVal(payload, "expedienteId");
                    string rutaRel = Str(payload, "rutaRelativa");
                    if (expId <= 0 || string.IsNullOrWhiteSpace(rutaRel))
                        throw new InvalidOperationException("Faltan datos para vincular la carpeta.");
                    string dir = ResolverRutaSegura(raiz, rutaRel);
                    if (!Directory.Exists(dir))
                        throw new DirectoryNotFoundException("La carpeta seleccionada no existe.");
                    GuardarVinculoAsunto(expId, ObtenerRutaRelativa(raiz, dir), UsuarioActual(context));
                    EscribirJson(context, new { ok = true, rutaVinculada = ObtenerRutaRelativa(raiz, dir) });
                    return;
                }

                if (accion == "desvincular_asunto")
                {
                    int expId = IntVal(payload, "expedienteId");
                    if (expId <= 0)
                        throw new InvalidOperationException("Expediente inválido.");
                    EliminarVinculoAsunto(expId);
                    EscribirJson(context, new { ok = true });
                    return;
                }

                if (accion == "eliminar")
                {
                    string rutaItem = Str(payload, "ruta");
                    string objetivo = ResolverRutaSegura(raiz, rutaItem);
                    if (string.Equals(objetivo.TrimEnd('\\'), raiz.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("No se puede eliminar la carpeta raíz.");

                    if (Directory.Exists(objetivo))
                        Directory.Delete(objetivo, true);
                    else if (File.Exists(objetivo))
                        File.Delete(objetivo);
                    else
                        throw new FileNotFoundException("El elemento no existe.");

                    EscribirJson(context, new { ok = true });
                    return;
                }
            }

            EscribirJson(context, new { ok = false, mensaje = "Acción no reconocida." });
        }
        catch (Exception ex)
        {
            EscribirJson(context, new { ok = false, mensaje = ex.Message });
        }
    }

    private static bool ValidarTokenSync(HttpContext c)
    {
        string esperado = ConfigurationManager.AppSettings["Legal:CarpetasSyncToken"] ?? string.Empty;
        if (string.IsNullOrWhiteSpace(esperado)) return false;
        string recibido = c.Request.Headers["X-Legal-Sync-Token"];
        if (string.IsNullOrWhiteSpace(recibido))
            recibido = c.Request["syncToken"];
        return string.Equals(esperado.Trim(), (recibido ?? string.Empty).Trim(), StringComparison.Ordinal);
    }

    private static bool TieneSesionValida(HttpContext c)
    {
        if (c.Session != null)
        {
            if (c.Session["userName"] != null && !string.IsNullOrWhiteSpace(Convert.ToString(c.Session["userName"])))
                return true;
            if (c.Session["usuario"] != null && !string.IsNullOrWhiteSpace(Convert.ToString(c.Session["usuario"])))
                return true;
        }
        return c.User != null && c.User.Identity != null && c.User.Identity.IsAuthenticated;
    }

    private static string ObtenerRaiz(HttpContext c)
    {
        string cfg = ConfigurationManager.AppSettings["Legal:CarpetasCompartidasRuta"];
        if (string.IsNullOrWhiteSpace(cfg))
            cfg = "~/App_Data/LegalCompartido";

        string ruta = cfg.StartsWith("~") ? c.Server.MapPath(cfg) : cfg;
        string full = Path.GetFullPath(ruta).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!Directory.Exists(full))
            Directory.CreateDirectory(full);
        return full;
    }

    private static string ResolverRutaSegura(string raiz, string rutaRelativa)
    {
        string rel = (rutaRelativa ?? string.Empty).Replace('/', Path.DirectorySeparatorChar).Trim();
        rel = rel.TrimStart(Path.DirectorySeparatorChar);
        if (rel.Contains("..") || rel.Contains(":"))
            throw new UnauthorizedAccessException("Ruta no permitida.");

        string combinada = string.IsNullOrEmpty(rel) ? raiz : Path.Combine(raiz, rel);
        string full = Path.GetFullPath(combinada);
        if (!full.StartsWith(raiz.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAccessException("Acceso denegado fuera de la carpeta raíz.");
        return full;
    }

    private static string LimpiarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return string.Empty;
        string limpio = nombre.Trim();
        foreach (char c in Path.GetInvalidFileNameChars())
            limpio = limpio.Replace(c, '_');
        if (limpio == "." || limpio == "..") return string.Empty;
        return limpio;
    }

    private static object ListarDirectorio(string raiz, string rutaRelativa)
    {
        string dir = ResolverRutaSegura(raiz, rutaRelativa);
        if (!Directory.Exists(dir))
            throw new DirectoryNotFoundException("La carpeta solicitada no existe.");

        DirectoryInfo info = new DirectoryInfo(dir);
        var carpetas = info.GetDirectories()
            .Where(d => (d.Attributes & FileAttributes.Hidden) == 0)
            .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .Select(d => new
            {
                nombre = d.Name,
                ruta = ObtenerRutaRelativa(raiz, d.FullName),
                modificado = d.LastWriteTime.ToString("dd/MM/yyyy HH:mm")
            })
            .ToList();

        var archivos = info.GetFiles()
            .Where(f => (f.Attributes & FileAttributes.Hidden) == 0 && !f.Name.StartsWith("~$"))
            .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .Select(f => new
            {
                nombre = f.Name,
                ruta = ObtenerRutaRelativa(raiz, f.FullName),
                extension = f.Extension.ToLowerInvariant(),
                tamanoBytes = f.Length,
                tamanoTexto = FormatearTamano(f.Length),
                modificado = f.LastWriteTime.ToString("dd/MM/yyyy HH:mm")
            })
            .ToList();

        return new
        {
            ok = true,
            rutaActual = ObtenerRutaRelativa(raiz, dir),
            carpetas = carpetas,
            archivos = archivos,
            servidorHora = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss")
        };
    }

    private static object ConstruirManifest(string raiz)
    {
        var carpetas = Directory.GetDirectories(raiz, "*", SearchOption.AllDirectories)
            .Select(d => new DirectoryInfo(d))
            .Where(d => (d.Attributes & FileAttributes.Hidden) == 0)
            .Select(d => ObtenerRutaRelativa(raiz, d.FullName))
            .ToList();

        var archivos = Directory.GetFiles(raiz, "*", SearchOption.AllDirectories)
            .Select(f => new FileInfo(f))
            .Where(f => (f.Attributes & FileAttributes.Hidden) == 0 && !f.Name.StartsWith("~$"))
            .Select(f => new
            {
                rutaRelativa = ObtenerRutaRelativa(raiz, f.FullName),
                tamano = f.Length,
                ultimaModificacionUtc = f.LastWriteTimeUtc.ToString("o"),
                hash = CalcularSha256(f.FullName)
            })
            .ToList();

        return new { ok = true, carpetas = carpetas, archivos = archivos };
    }

    private static void SubirArchivos(HttpContext context, string raiz)
    {
        string rutaRel = context.Request.Form["ruta"] ?? string.Empty;
        string destinoDir = ResolverRutaSegura(raiz, rutaRel);
        if (!Directory.Exists(destinoDir))
            Directory.CreateDirectory(destinoDir);

        if (context.Request.Files.Count == 0)
            throw new InvalidOperationException("No se recibió ningún archivo.");

        int guardados = 0;
        for (int i = 0; i < context.Request.Files.Count; i++)
        {
            HttpPostedFile file = context.Request.Files[i];
            if (file == null || file.ContentLength <= 0) continue;

            string nombre = LimpiarNombre(Path.GetFileName(file.FileName));
            string ext = Path.GetExtension(nombre);
            if (ExtensionesBloqueadas.Contains(ext))
                throw new InvalidOperationException("Tipo de archivo no permitido: " + ext);

            string rutaFinal = Path.Combine(destinoDir, nombre);
            if (!rutaFinal.StartsWith(raiz, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Ruta no permitida.");

            file.SaveAs(rutaFinal);
            guardados++;
        }

        EscribirJson(context, new { ok = true, guardados = guardados });
    }

    private static void SyncSubirArchivo(HttpContext context, string raiz)
    {
        string rutaRel = context.Request.Form["rutaRelativa"] ?? string.Empty;
        string utcStr = context.Request.Form["ultimaModificacionUtc"] ?? string.Empty;
        if (string.IsNullOrWhiteSpace(rutaRel) || context.Request.Files.Count == 0)
            throw new InvalidOperationException("Faltan parámetros de sincronización.");

        string destino = ResolverRutaSegura(raiz, rutaRel);
        string ext = Path.GetExtension(destino);
        if (ExtensionesBloqueadas.Contains(ext))
            throw new InvalidOperationException("Extensión no permitida: " + ext);

        string dir = Path.GetDirectoryName(destino);
        if (!Directory.Exists(dir))
            Directory.CreateDirectory(dir);

        context.Request.Files[0].SaveAs(destino);

        DateTime utc;
        if (!string.IsNullOrWhiteSpace(utcStr) && DateTime.TryParse(utcStr, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out utc))
            File.SetLastWriteTimeUtc(destino, utc);

        EscribirJson(context, new { ok = true });
    }

    private static void DescargarArchivo(HttpContext context, string raiz)
    {
        string ruta = context.Request["ruta"] ?? string.Empty;
        string archivo = ResolverRutaSegura(raiz, ruta);
        if (!File.Exists(archivo))
        {
            context.Response.StatusCode = 404;
            context.Response.Write("Archivo no encontrado.");
            return;
        }

        string nombre = Path.GetFileName(archivo);
        string ext = Path.GetExtension(nombre);
        string mime = MimeTypes.ContainsKey(ext) ? MimeTypes[ext] : "application/octet-stream";
        bool inline = string.Equals(context.Request["inline"], "1", StringComparison.Ordinal);

        context.Response.Clear();
        context.Response.ClearHeaders();
        context.Response.ContentType = mime;
        context.Response.AddHeader("Content-Disposition", (inline ? "inline" : "attachment") + "; filename=\"" + HttpUtility.UrlEncode(nombre).Replace("+", " ") + "\"");
        context.Response.TransmitFile(archivo);
        context.Response.Flush();
        context.ApplicationInstance.CompleteRequest();
    }

    private static string ObtenerRutaRelativa(string raiz, string rutaCompleta)
    {
        string r = raiz.TrimEnd(Path.DirectorySeparatorChar);
        string f = Path.GetFullPath(rutaCompleta).TrimEnd(Path.DirectorySeparatorChar);
        if (f.Length <= r.Length) return string.Empty;
        return f.Substring(r.Length).TrimStart(Path.DirectorySeparatorChar).Replace('\\', '/');
    }

    private static string CalcularSha256(string path)
    {
        using (var sha = SHA256.Create())
        using (var stream = File.OpenRead(path))
        {
            byte[] hash = sha.ComputeHash(stream);
            return BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
        }
    }

    private static string FormatearTamano(long bytes)
    {
        if (bytes < 1024) return bytes + " B";
        double kb = bytes / 1024.0;
        if (kb < 1024) return kb.ToString("0.0") + " KB";
        double mb = kb / 1024.0;
        return mb.ToString("0.0") + " MB";
    }

    private static Dictionary<string, object> LeerPayload(HttpContext c, ref string accion)
    {
        c.Request.InputStream.Position = 0;
        using (var sr = new StreamReader(c.Request.InputStream))
        {
            string body = sr.ReadToEnd();
            if (string.IsNullOrWhiteSpace(body))
                return new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

            var dict = Json.Deserialize<Dictionary<string, object>>(body) ?? new Dictionary<string, object>();
            if (string.IsNullOrEmpty(accion) && dict.ContainsKey("accion") && dict["accion"] != null)
                accion = Convert.ToString(dict["accion"]).Trim().ToLowerInvariant();
            return dict;
        }
    }

    private static string Str(Dictionary<string, object> d, string k)
    {
        return (d != null && d.ContainsKey(k) && d[k] != null) ? Convert.ToString(d[k]).Trim() : string.Empty;
    }

    private static int IntVal(Dictionary<string, object> d, string k)
    {
        int v = 0;
        if (d != null && d.ContainsKey(k) && d[k] != null)
            int.TryParse(Convert.ToString(d[k]), out v);
        return v;
    }

    private static string UsuarioActual(HttpContext c)
    {
        if (c.Session != null)
        {
            if (c.Session["userName"] != null && !string.IsNullOrWhiteSpace(Convert.ToString(c.Session["userName"])))
                return Convert.ToString(c.Session["userName"]).Trim();
            if (c.Session["usuario"] != null && !string.IsNullOrWhiteSpace(Convert.ToString(c.Session["usuario"])))
                return Convert.ToString(c.Session["usuario"]).Trim();
        }
        if (c.User != null && c.User.Identity != null && c.User.Identity.IsAuthenticated)
            return c.User.Identity.Name;
        return "Equipo Legal";
    }

    private static void AsegurarTablaVinculos(SqlConnection con)
    {
        string sql = @"
            IF OBJECT_ID('dbo.LegalAsuntoCarpetas', 'U') IS NULL
            BEGIN
                CREATE TABLE dbo.LegalAsuntoCarpetas (
                    Id INT IDENTITY(1,1) PRIMARY KEY,
                    ExpedienteId INT NOT NULL,
                    RutaRelativa NVARCHAR(500) NOT NULL,
                    UsuarioRegistro NVARCHAR(120) NULL,
                    FechaRegistro DATETIME NOT NULL DEFAULT(GETDATE())
                );
                CREATE INDEX IX_LegalAsuntoCarpetas_Exp ON dbo.LegalAsuntoCarpetas(ExpedienteId);
            END";
        using (var cmd = new SqlCommand(sql, con))
            cmd.ExecuteNonQuery();
    }

    private static void GuardarVinculoAsunto(int expedienteId, string rutaRelativa, string usuario)
    {
        using (var con = LegalConexion.ObtenerConexion())
        {
            con.Open();
            AsegurarTablaVinculos(con);
            string sql = @"
                DELETE FROM dbo.LegalAsuntoCarpetas WHERE ExpedienteId = @ExpId;
                INSERT INTO dbo.LegalAsuntoCarpetas (ExpedienteId, RutaRelativa, UsuarioRegistro, FechaRegistro)
                VALUES (@ExpId, @Ruta, @Usu, DATEADD(hour, -5, GETUTCDATE()));";
            using (var cmd = new SqlCommand(sql, con))
            {
                cmd.Parameters.AddWithValue("@ExpId", expedienteId);
                cmd.Parameters.AddWithValue("@Ruta", rutaRelativa);
                cmd.Parameters.AddWithValue("@Usu", usuario ?? "Equipo Legal");
                cmd.ExecuteNonQuery();
            }
        }
    }

    private static void EliminarVinculoAsunto(int expedienteId)
    {
        using (var con = LegalConexion.ObtenerConexion())
        {
            con.Open();
            AsegurarTablaVinculos(con);
            using (var cmd = new SqlCommand("DELETE FROM dbo.LegalAsuntoCarpetas WHERE ExpedienteId = @ExpId", con))
            {
                cmd.Parameters.AddWithValue("@ExpId", expedienteId);
                cmd.ExecuteNonQuery();
            }
        }
    }

    private static object ListarPorAsunto(string raiz, int expedienteId)
    {
        if (expedienteId <= 0)
            return new { ok = true, vinculada = false };

        string rutaVinculada = string.Empty;
        using (var con = LegalConexion.ObtenerConexion())
        {
            con.Open();
            AsegurarTablaVinculos(con);
            using (var cmd = new SqlCommand("SELECT TOP 1 RutaRelativa FROM dbo.LegalAsuntoCarpetas WHERE ExpedienteId = @ExpId ORDER BY Id DESC", con))
            {
                cmd.Parameters.AddWithValue("@ExpId", expedienteId);
                object res = cmd.ExecuteScalar();
                if (res != null && res != DBNull.Value)
                    rutaVinculada = Convert.ToString(res).Trim();
            }
        }

        if (string.IsNullOrEmpty(rutaVinculada))
            return new { ok = true, vinculada = false };

        string dir = ResolverRutaSegura(raiz, rutaVinculada);
        if (!Directory.Exists(dir))
            return new { ok = true, vinculada = true, rutaVinculada = rutaVinculada, noEncontrada = true, carpetas = new object[0], archivos = new object[0] };

        DirectoryInfo info = new DirectoryInfo(dir);
        var carpetas = info.GetDirectories()
            .Where(d => (d.Attributes & FileAttributes.Hidden) == 0)
            .OrderBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .Select(d => new { nombre = d.Name, ruta = ObtenerRutaRelativa(raiz, d.FullName), modificado = d.LastWriteTime.ToString("dd/MM/yyyy HH:mm") })
            .ToList();

        var archivos = info.GetFiles()
            .Where(f => (f.Attributes & FileAttributes.Hidden) == 0 && !f.Name.StartsWith("~$"))
            .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .Select(f => new
            {
                nombre = f.Name,
                ruta = ObtenerRutaRelativa(raiz, f.FullName),
                extension = f.Extension.ToLowerInvariant(),
                tamanoTexto = FormatearTamano(f.Length),
                modificado = f.LastWriteTime.ToString("dd/MM/yyyy HH:mm")
            })
            .ToList();

        return new { ok = true, vinculada = true, rutaVinculada = rutaVinculada, noEncontrada = false, carpetas = carpetas, archivos = archivos };
    }

    private static string NormalizarTexto(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;
        string norm = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();
        foreach (char c in norm)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(char.ToLowerInvariant(c));
        }
        return sb.ToString().Normalize(NormalizationForm.FormC).Trim();
    }

    private static object BuscarCarpetas(string raiz, string q, string cliente)
    {
        string qNorm = NormalizarTexto(q);
        string cliNorm = NormalizarTexto(cliente);
        var palabrasCli = cliNorm.Split(new[] { ' ', '.', ',', '-' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length >= 3)
            .ToList();

        var lista = Directory.GetDirectories(raiz, "*", SearchOption.AllDirectories)
            .Select(d => new DirectoryInfo(d))
            .Where(d => (d.Attributes & FileAttributes.Hidden) == 0)
            .Select(d =>
            {
                string rel = ObtenerRutaRelativa(raiz, d.FullName);
                string relNorm = NormalizarTexto(rel);
                string nomNorm = NormalizarTexto(d.Name);
                bool sugerida = false;
                if (!string.IsNullOrEmpty(cliNorm))
                {
                    if (nomNorm.Contains(cliNorm) || cliNorm.Contains(nomNorm))
                        sugerida = true;
                    else if (palabrasCli.Count >= 2 && palabrasCli.All(p => nomNorm.Contains(p)))
                        sugerida = true;
                }
                return new { ruta = rel, nombre = d.Name, relNorm = relNorm, sugerida = sugerida };
            })
            .Where(x => string.IsNullOrEmpty(qNorm) || x.relNorm.Contains(qNorm))
            .OrderByDescending(x => x.sugerida)
            .ThenBy(x => x.ruta, StringComparer.OrdinalIgnoreCase)
            .Take(80)
            .Select(x => new { ruta = x.ruta, nombre = x.nombre, sugerida = x.sugerida })
            .ToList();

        return new { ok = true, carpetas = lista };
    }

    private static void EscribirJson(HttpContext c, object obj)
    {
        c.Response.ContentType = "application/json; charset=utf-8";
        c.Response.Write(Json.Serialize(obj));
    }
}
