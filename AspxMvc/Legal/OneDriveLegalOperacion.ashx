<%@ WebHandler Language="C#" Class="OneDriveLegalOperacion" %>
<%@ Assembly Name="AspxMvc" %>
<%@ Assembly Name="EPPlus" %>
<%@ Assembly Name="ExcelDataReader" %>
<%@ Assembly Name="System.Net.Http, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a" %>
<%@ Assembly Name="System.Xml, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089" %>

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.Security;
using System.Web.SessionState;
using System.Xml;
using AspxMvc.Legal.Datos;
using ExcelDataReader;
using OfficeOpenXml;
using OfficeOpenXml.Style;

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

                if (accion == "preview")
                {
                    string subRuta = NormalizarSubRuta(context.Request["ruta"] ?? "");
                    if (string.IsNullOrEmpty(subRuta))
                        throw new InvalidOperationException("Ruta de archivo inválida.");
                    string ext = (Path.GetExtension(subRuta) ?? "").ToLowerInvariant();
                    if ((ext == ".docx" || ext == ".doc" || ext == ".pptx" || ext == ".ppt") && SoportaConversionPdf(accessToken, raiz, subRuta))
                    {
                        ResponderJson(context, js, 200, new { ok = true, mode = "pdf", previewUrl = "" });
                        return;
                    }
                    string previewUrl = ObtenerPreviewUrl(js, accessToken, raiz, subRuta);
                    ResponderJson(context, js, 200, new { ok = true, mode = string.IsNullOrEmpty(previewUrl) ? "web" : "iframe", previewUrl = previewUrl });
                    return;
                }

                if (accion == "pdf_preview")
                {
                    string subRuta = NormalizarSubRuta(context.Request["ruta"] ?? "");
                    if (string.IsNullOrEmpty(subRuta))
                        throw new InvalidOperationException("Ruta de archivo inválida.");
                    DescargarArchivoComoPdf(context, accessToken, raiz, subRuta);
                    return;
                }

                if (accion == "visor_office")
                {
                    string subRuta = NormalizarSubRuta(context.Request["ruta"] ?? "");
                    if (string.IsNullOrEmpty(subRuta))
                        throw new InvalidOperationException("Ruta de archivo inválida.");
                    RenderizarVisorOfficeHtml(context, accessToken, raiz, subRuta);
                    return;
                }

                if (accion == "vincular_carpeta_asunto")
                {
                    int expId = 0;
                    int.TryParse(payload != null && payload.ContainsKey("expedienteId") ? Convert.ToString(payload["expedienteId"] ?? "0") : (context.Request["expedienteId"] ?? "0"), out expId);
                    if (expId <= 0) throw new InvalidOperationException("Expediente inválido.");
                    string rutaCarp = NormalizarSubRuta(payload != null && payload.ContainsKey("ruta") ? Convert.ToString(payload["ruta"] ?? "") : (context.Request["ruta"] ?? ""));
                    bool crear = payload != null && payload.ContainsKey("crear") && Convert.ToBoolean(payload["crear"]);
                    string nuevoNom = LimpiarNombreSegmento(payload != null && payload.ContainsKey("nuevoNombre") ? Convert.ToString(payload["nuevoNombre"] ?? "") : "");
                    if (crear && !string.IsNullOrEmpty(nuevoNom))
                    {
                        CrearCarpeta(accessToken, raiz, rutaCarp, nuevoNom);
                        rutaCarp = string.IsNullOrEmpty(rutaCarp) ? nuevoNom : (rutaCarp + "/" + nuevoNom);
                    }
                    using (var cmdCol = new SqlCommand("IF COL_LENGTH('dbo.LegalExpedientes','RutaCarpetaNube') IS NULL ALTER TABLE dbo.LegalExpedientes ADD RutaCarpetaNube NVARCHAR(300) NULL;", con))
                        cmdCol.ExecuteNonQuery();
                    using (var cmdUpd = new SqlCommand("UPDATE dbo.LegalExpedientes SET RutaCarpetaNube = @R WHERE ExpedienteId = @Id", con))
                    {
                        cmdUpd.Parameters.AddWithValue("@R", string.IsNullOrEmpty(rutaCarp) ? (object)DBNull.Value : rutaCarp);
                        cmdUpd.Parameters.AddWithValue("@Id", expId);
                        cmdUpd.ExecuteNonQuery();
                    }
                    ResponderJson(context, js, 200, new { ok = true, ruta = rutaCarp });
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

                if (accion == "renombrar")
                {
                    string subRuta = NormalizarSubRuta(payload != null && payload.ContainsKey("ruta") ? Convert.ToString(payload["ruta"] ?? "") : (context.Request["ruta"] ?? ""));
                    string nuevoNombre = LimpiarNombreSegmento(payload != null && payload.ContainsKey("nuevoNombre") ? Convert.ToString(payload["nuevoNombre"] ?? "") : (context.Request["nuevoNombre"] ?? ""));
                    if (string.IsNullOrEmpty(subRuta) || string.IsNullOrEmpty(nuevoNombre))
                        throw new InvalidOperationException("Ingresa un nombre válido.");
                    RenombrarElemento(accessToken, raiz, subRuta, nuevoNombre);
                    ResponderJson(context, js, 200, new { ok = true });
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
            if (s.IndexOfAny(new[] { '\0', '\r', '\n' }) >= 0)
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
        return string.Join("/", Array.ConvertAll(segs, Uri.EscapeDataString));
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

        carpetas.Sort((x, y) => string.Compare(Convert.ToString(x["nombre"]), Convert.ToString(y["nombre"]), StringComparison.OrdinalIgnoreCase));
        archivos.Sort((x, y) => string.Compare(Convert.ToString(x["nombre"]), Convert.ToString(y["nombre"]), StringComparison.OrdinalIgnoreCase));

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
        string ext = (Path.GetExtension(nombre) ?? "").ToLowerInvariant();
        string mime = MimeMapping.GetMimeMapping(nombre);
        if (inline && (ext == ".txt" || ext == ".csv" || ext == ".log" || ext == ".json" || ext == ".xml" || ext == ".md"))
            mime = "text/plain; charset=utf-8";
        else if (inline && ext == ".pdf")
            mime = "application/pdf";

        context.Response.Clear();
        context.Response.ContentType = string.IsNullOrEmpty(mime) ? "application/octet-stream" : mime;
        string disp = inline ? "inline" : "attachment";
        string safeAscii = nombre.Replace("\"", "").Replace("\r", "").Replace("\n", "");
        context.Response.AddHeader("Content-Disposition", disp + "; filename=\"" + safeAscii + "\"; filename*=UTF-8''" + Uri.EscapeDataString(nombre));
        if (resp.Content.Headers.ContentLength.HasValue)
            context.Response.AddHeader("Content-Length", resp.Content.Headers.ContentLength.Value.ToString());

        using (var s = resp.Content.ReadAsStreamAsync().Result)
        {
            s.CopyTo(context.Response.OutputStream);
        }
        context.Response.Flush();
        context.ApplicationInstance.CompleteRequest();
    }

    private static void RenderizarVisorOfficeHtml(HttpContext context, string accessToken, string raiz, string subRuta)
    {
        string pathEnc = ConstruirRutaGraph(raiz, subRuta);
        string url = "https://graph.microsoft.com/v1.0/me/drive/root:/" + pathEnc + ":/content";
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var resp = Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead).Result;
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("No se pudo leer el archivo (" + (int)resp.StatusCode + ").");

        string ext = (Path.GetExtension(subRuta) ?? "").ToLowerInvariant();
        string bodyHtml;
        try
        {
            using (var ms = new MemoryStream())
            {
                using (var s = resp.Content.ReadAsStreamAsync().Result)
                {
                    s.CopyTo(ms);
                }
                ms.Position = 0;
                if (ext == ".xlsx" || ext == ".xlsm" || ext == ".xls")
                    bodyHtml = RenderizarExcelHtml(ms, ext);
                else if (ext == ".docx")
                    bodyHtml = RenderizarDocxHtml(ms);
                else
                    bodyHtml = "<div style='padding:32px;text-align:center;color:#475569;font-family:Segoe UI,Arial,sans-serif;'>Formato no compatible con visor interno. Utiliza el botón <strong>Descargar</strong>.</div>";
            }
        }
        catch (Exception exVisor)
        {
            bodyHtml = "<div style='padding:36px 24px;text-align:center;font-family:Segoe UI,Arial,sans-serif;color:#334155;'>" +
                "<div style='font-size:15px;font-weight:700;color:#0f172a;margin-bottom:8px;'>No se pudo generar la vista previa de este documento</div>" +
                "<div style='font-size:13px;color:#64748b;max-width:440px;margin:0 auto;'>Es posible que el archivo esté protegido con contraseña o tenga un formato especial. Puedes abrirlo usando el botón <strong>Descargar</strong> en la parte superior.</div>" +
                "<div style='display:none;'>" + HttpUtility.HtmlEncode(exVisor.Message) + "</div></div>";
        }

        context.Response.Clear();
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Write(bodyHtml);
        context.Response.Flush();
        context.ApplicationInstance.CompleteRequest();
    }

    private static string ColorExcelACss(ExcelColor col, bool esFondo = false)
    {
        if (col == null) return "";
        if (col.Indexed == 64 || col.Indexed == 65) return "";
        bool tieneRgb = !string.IsNullOrEmpty(col.Rgb);
        bool tieneTheme = !string.IsNullOrEmpty(col.Theme);
        if (!tieneRgb && !tieneTheme && col.Indexed <= 0) return "";

        string hex = col.Rgb;
        if (string.IsNullOrEmpty(hex))
        {
            try { hex = col.LookupColor(); } catch { hex = ""; }
        }
        if (string.IsNullOrEmpty(hex)) return "";
        hex = hex.Trim().TrimStart('#');
        if (hex.Length == 8)
        {
            if (hex.StartsWith("00", StringComparison.OrdinalIgnoreCase)) return "";
            hex = hex.Substring(2);
        }
        if (hex.Length != 6) return "";
        string css = "#" + hex;
        if (esFondo && !tieneRgb && css.Equals("#000000", StringComparison.OrdinalIgnoreCase))
            return "";
        return css;
    }

    private static string BordeExcelACss(ExcelBorderItem b, string lado)
    {
        if (b == null || b.Style == ExcelBorderStyle.None)
            return "border-" + lado + ":1px solid #e2e8f0;";
        string ancho = "1px";
        string tipo = "solid";
        if (b.Style == ExcelBorderStyle.Medium || b.Style == ExcelBorderStyle.MediumDashed || b.Style == ExcelBorderStyle.MediumDashDot || b.Style == ExcelBorderStyle.MediumDashDotDot)
            ancho = "2px";
        else if (b.Style == ExcelBorderStyle.Thick)
            ancho = "2.5px";
        else if (b.Style == ExcelBorderStyle.Double)
        {
            ancho = "3px";
            tipo = "double";
        }
        else if (b.Style == ExcelBorderStyle.Dotted || b.Style == ExcelBorderStyle.Hair)
            tipo = "dotted";
        else if (b.Style == ExcelBorderStyle.Dashed || b.Style == ExcelBorderStyle.DashDot || b.Style == ExcelBorderStyle.DashDotDot)
            tipo = "dashed";

        string col = ColorExcelACss(b.Color);
        if (string.IsNullOrEmpty(col)) col = "#334155";
        return "border-" + lado + ":" + ancho + " " + tipo + " " + col + ";";
    }

    private static string RenderizarExcelHtml(Stream ms, string ext)
    {
        if (ext == ".xls")
            return RenderizarExcelLegacyHtml(ms);

        var sbTabs = new StringBuilder();
        var sbSheets = new StringBuilder();

        using (var pkg = new ExcelPackage(ms))
        {
            int idx = 0;
            foreach (var ws in pkg.Workbook.Worksheets)
            {
                string sheetName = string.IsNullOrWhiteSpace(ws.Name) ? ("Hoja " + (idx + 1)) : ws.Name;
                string actTab = idx == 0 ? " active" : "";
                string disp = idx == 0 ? "block" : "none";
                sbTabs.Append("<button type='button' class='xl-tab").Append(actTab).Append("' onclick='verHoja(").Append(idx).Append(",this)'>")
                      .Append(HttpUtility.HtmlEncode(sheetName)).Append("</button>");

                sbSheets.Append("<div class='xl-sheet' id='xlSheet_").Append(idx).Append("' style='display:").Append(disp).Append(";'>");
                if (ws.Dimension == null)
                {
                    sbSheets.Append("<div style='padding:24px;color:#64748b;font-size:13px;'>Hoja vacía.</div></div>");
                    idx++;
                    continue;
                }

                int maxRow = Math.Min(ws.Dimension.End.Row, 1500);
                int maxCol = Math.Min(ws.Dimension.End.Column, 60);

                var mergeStart = new Dictionary<string, int[]>();
                var mergeSkip = new HashSet<string>();
                foreach (string mAddr in ws.MergedCells)
                {
                    if (string.IsNullOrEmpty(mAddr)) continue;
                    var addr = new ExcelAddress(mAddr);
                    int r1 = addr.Start.Row, c1 = addr.Start.Column;
                    int r2 = Math.Min(addr.End.Row, maxRow), c2 = Math.Min(addr.End.Column, maxCol);
                    if (r1 > maxRow || c1 > maxCol) continue;
                    int rs = Math.Max(1, r2 - r1 + 1);
                    int cs = Math.Max(1, c2 - c1 + 1);
                    mergeStart[r1 + ":" + c1] = new[] { rs, cs };
                    for (int rr = r1; rr <= r2; rr++)
                        for (int cc = c1; cc <= c2; cc++)
                            if (!(rr == r1 && cc == c1))
                                mergeSkip.Add(rr + ":" + cc);
                }

                sbSheets.Append("<table><colgroup><col style='width:38px;'>");
                for (int c = 1; c <= maxCol; c++)
                {
                    var colObj = ws.Column(c);
                    if (colObj.Hidden)
                    {
                        sbSheets.Append("<col style='display:none;'>");
                    }
                    else
                    {
                        double w = colObj.Width > 0 ? colObj.Width : ws.DefaultColWidth;
                        if (w <= 0) w = 10;
                        int px = (int)Math.Round(Math.Max(28, Math.Min(520, w * 7.8)));
                        sbSheets.Append("<col style='width:").Append(px).Append("px;'>");
                    }
                }
                sbSheets.Append("</colgroup><tbody>");

                for (int r = 1; r <= maxRow; r++)
                {
                    var rowObj = ws.Row(r);
                    if (rowObj.Hidden) continue;
                    string rowStyle = (rowObj.CustomHeight && rowObj.Height > 0)
                        ? (" style='height:" + Math.Round(rowObj.Height * 1.33) + "px;'") : "";
                    sbSheets.Append("<tr").Append(rowStyle).Append("><td class='xl-rn'>").Append(r).Append("</td>");

                    for (int c = 1; c <= maxCol; c++)
                    {
                        string key = r + ":" + c;
                        if (mergeSkip.Contains(key)) continue;

                        var cell = ws.Cells[r, c];
                        var st = cell.Style;
                        var css = new StringBuilder();

                        if (ws.Column(c).Hidden) css.Append("display:none;");

                        if (st.Fill != null && st.Fill.PatternType != ExcelFillStyle.None)
                        {
                            string bg = ColorExcelACss(st.Fill.BackgroundColor, true);
                            if (!string.IsNullOrEmpty(bg))
                                css.Append("background-color:").Append(bg).Append(";");
                        }

                        if (st.Font != null)
                        {
                            if (st.Font.Bold) css.Append("font-weight:700;");
                            if (st.Font.Italic) css.Append("font-style:italic;");
                            if (st.Font.UnderLine) css.Append("text-decoration:underline;");
                            else if (st.Font.Strike) css.Append("text-decoration:line-through;");
                            if (st.Font.Size > 0)
                            {
                                double fz = Math.Max(8.5, Math.Min(24, st.Font.Size));
                                css.Append("font-size:").Append(fz.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append("pt;");
                            }
                            string fg = ColorExcelACss(st.Font.Color);
                            if (!string.IsNullOrEmpty(fg))
                                css.Append("color:").Append(fg).Append(";");
                        }

                        if (st.Border != null)
                        {
                            css.Append(BordeExcelACss(st.Border.Top, "top"));
                            css.Append(BordeExcelACss(st.Border.Right, "right"));
                            css.Append(BordeExcelACss(st.Border.Bottom, "bottom"));
                            css.Append(BordeExcelACss(st.Border.Left, "left"));
                        }

                        object val = cell.Value;
                        if (st.HorizontalAlignment == ExcelHorizontalAlignment.Center || st.HorizontalAlignment == ExcelHorizontalAlignment.CenterContinuous)
                            css.Append("text-align:center;");
                        else if (st.HorizontalAlignment == ExcelHorizontalAlignment.Right)
                            css.Append("text-align:right;");
                        else if (st.HorizontalAlignment == ExcelHorizontalAlignment.Justify)
                            css.Append("text-align:justify;");
                        else if (st.HorizontalAlignment == ExcelHorizontalAlignment.Left)
                            css.Append("text-align:left;");
                        else if (val is int || val is long || val is double || val is decimal || val is float || val is DateTime)
                            css.Append("text-align:right;");

                        if (st.VerticalAlignment == ExcelVerticalAlignment.Top)
                            css.Append("vertical-align:top;");
                        else if (st.VerticalAlignment == ExcelVerticalAlignment.Center)
                            css.Append("vertical-align:middle;");
                        else
                            css.Append("vertical-align:bottom;");

                        if (st.WrapText)
                            css.Append("white-space:pre-wrap;word-break:break-word;");
                        else
                            css.Append("white-space:nowrap;");

                        string spanAttr = "";
                        int[] span;
                        if (mergeStart.TryGetValue(key, out span))
                        {
                            if (span[0] > 1) spanAttr += " rowspan='" + span[0] + "'";
                            if (span[1] > 1) spanAttr += " colspan='" + span[1] + "'";
                        }

                        string txt = "";
                        try { txt = cell.Text ?? ""; } catch { txt = val != null ? Convert.ToString(val) : ""; }
                        if (string.IsNullOrEmpty(txt) && val != null)
                        {
                            if (val is DateTime)
                            {
                                var dt = (DateTime)val;
                                txt = (dt.Hour == 0 && dt.Minute == 0 && dt.Second == 0) ? dt.ToString("dd/MM/yyyy") : dt.ToString("dd/MM/yyyy HH:mm");
                            }
                            else txt = Convert.ToString(val);
                        }

                        sbSheets.Append("<td").Append(spanAttr).Append(" style='").Append(css.ToString()).Append("'>")
                                .Append(string.IsNullOrEmpty(txt) ? "&nbsp;" : HttpUtility.HtmlEncode(txt))
                                .Append("</td>");
                    }
                    sbSheets.Append("</tr>");
                }

                sbSheets.Append("</tbody></table></div>");
                idx++;
            }
        }

        return EnvolverExcelHtml(sbTabs.ToString(), sbSheets.ToString());
    }

    private static string EnvolverExcelHtml(string tabsHtml, string sheetsHtml)
    {
        return "<!DOCTYPE html><html><head><meta charset='utf-8'><style>" +
            "*{box-sizing:border-box;} body{margin:0;font-family:Calibri,Segoe UI,Arial,sans-serif;background:#f8fafc;color:#0f172a;display:flex;flex-direction:column;height:100vh;}" +
            ".xl-tabs{display:flex;gap:6px;padding:8px 12px;background:#f1f5f9;border-bottom:1px solid #cbd5e1;overflow-x:auto;flex-shrink:0;}" +
            ".xl-tab{padding:5px 12px;border-radius:9999px;border:1px solid #cbd5e1;background:#fff;color:#334155;font-size:12px;font-weight:700;cursor:pointer;white-space:nowrap;}" +
            ".xl-tab.active{background:#0f4c81;border-color:#0f4c81;color:#fff;}" +
            ".xl-wrap{flex:1;overflow:auto;background:#fff;padding:8px;}" +
            "table{border-collapse:collapse;table-layout:fixed;font-size:11pt;}" +
            "td{padding:3px 6px;overflow:hidden;text-overflow:ellipsis;}" +
            ".xl-rn{background:#f1f5f9;color:#64748b;font-size:11px;text-align:center;width:38px;user-select:none;font-weight:600;border:1px solid #cbd5e1;}" +
            "</style></head><body>" +
            "<div class='xl-tabs'>" + tabsHtml + "</div>" +
            "<div class='xl-wrap'>" + sheetsHtml + "</div>" +
            "<script>function verHoja(i,btn){document.querySelectorAll('.xl-sheet').forEach(function(s){s.style.display='none';});document.querySelectorAll('.xl-tab').forEach(function(b){b.classList.remove('active');});var el=document.getElementById('xlSheet_'+i);if(el)el.style.display='block';if(btn)btn.classList.add('active');}</scr" + "ipt>" +
            "</body></html>";
    }

    private static string RenderizarExcelLegacyHtml(Stream ms)
    {
        var sbTabs = new StringBuilder();
        var sbSheets = new StringBuilder();
        using (var reader = ExcelReaderFactory.CreateReader(ms))
        {
            int idx = 0;
            do
            {
                string sheetName = string.IsNullOrWhiteSpace(reader.Name) ? ("Hoja " + (idx + 1)) : reader.Name;
                string actTab = idx == 0 ? " active" : "";
                string disp = idx == 0 ? "block" : "none";
                sbTabs.Append("<button type='button' class='xl-tab").Append(actTab).Append("' onclick='verHoja(").Append(idx).Append(",this)'>")
                      .Append(HttpUtility.HtmlEncode(sheetName)).Append("</button>");

                sbSheets.Append("<div class='xl-sheet' id='xlSheet_").Append(idx).Append("' style='display:").Append(disp).Append(";'><table><tbody>");
                int rowCount = 0;
                while (reader.Read() && rowCount < 1500)
                {
                    sbSheets.Append("<tr><td class='xl-rn'>").Append(rowCount + 1).Append("</td>");
                    int cols = Math.Min(reader.FieldCount, 60);
                    for (int c = 0; c < cols; c++)
                    {
                        object val = reader.GetValue(c);
                        string txt = "";
                        if (val != null)
                        {
                            if (val is DateTime)
                            {
                                var dt = (DateTime)val;
                                txt = (dt.Hour == 0 && dt.Minute == 0 && dt.Second == 0) ? dt.ToString("dd/MM/yyyy") : dt.ToString("dd/MM/yyyy HH:mm");
                            }
                            else txt = Convert.ToString(val);
                        }
                        sbSheets.Append("<td>").Append(HttpUtility.HtmlEncode(txt)).Append("</td>");
                    }
                    sbSheets.Append("</tr>");
                    rowCount++;
                }
                sbSheets.Append("</tbody></table></div>");
                idx++;
            } while (reader.NextResult());
        }

        return "<!DOCTYPE html><html><head><meta charset='utf-8'><style>" +
            "*{box-sizing:border-box;} body{margin:0;font-family:Segoe UI,Arial,sans-serif;background:#f8fafc;color:#0f172a;display:flex;flex-direction:column;height:100vh;}" +
            ".xl-tabs{display:flex;gap:6px;padding:8px 12px;background:#f1f5f9;border-bottom:1px solid #cbd5e1;overflow-x:auto;flex-shrink:0;}" +
            ".xl-tab{padding:5px 12px;border-radius:9999px;border:1px solid #cbd5e1;background:#fff;color:#334155;font-size:12px;font-weight:700;cursor:pointer;white-space:nowrap;}" +
            ".xl-tab.active{background:#0f4c81;border-color:#0f4c81;color:#fff;}" +
            ".xl-wrap{flex:1;overflow:auto;background:#fff;}" +
            "table{border-collapse:collapse;font-size:12.5px;min-width:100%;}" +
            "td{border:1px solid #e2e8f0;padding:6px 10px;white-space:pre-wrap;vertical-align:top;max-width:340px;}" +
            "tr:first-child td:not(.xl-rn){background:#f8fafc;font-weight:700;color:#0f172a;}" +
            ".xl-rn{background:#f1f5f9;color:#64748b;font-size:11px;text-align:center;width:36px;user-select:none;font-weight:600;}" +
            "</style></head><body>" +
            "<div class='xl-tabs'>" + sbTabs.ToString() + "</div>" +
            "<div class='xl-wrap'>" + sbSheets.ToString() + "</div>" +
            "<script>function verHoja(i,btn){document.querySelectorAll('.xl-sheet').forEach(function(s){s.style.display='none';});document.querySelectorAll('.xl-tab').forEach(function(b){b.classList.remove('active');});var el=document.getElementById('xlSheet_'+i);if(el)el.style.display='block';if(btn)btn.classList.add('active');}</scr" + "ipt>" +
            "</body></html>";
    }

    private static string RenderizarDocxHtml(Stream ms)
    {
        var sb = new StringBuilder();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
        {
            var entry = zip.GetEntry("word/document.xml");
            if (entry == null)
                return "<div style='padding:32px;text-align:center;color:#475569;'>El archivo Word no contiene contenido legible.</div>";

            var doc = new XmlDocument();
            using (var es = entry.Open()) doc.Load(es);
            var ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("w", "http://schemas.openxmlformats.org/wordprocessingml/2006/main");

            var bodyNode = doc.SelectSingleNode("//w:body", ns);
            if (bodyNode != null)
            {
                foreach (XmlNode child in bodyNode.ChildNodes)
                {
                    if (child.LocalName == "p")
                        sb.Append(RenderizarParrafoDocx(child, ns));
                    else if (child.LocalName == "tbl")
                    {
                        sb.Append("<table>");
                        foreach (XmlNode tr in child.SelectNodes("w:tr", ns))
                        {
                            sb.Append("<tr>");
                            foreach (XmlNode tc in tr.SelectNodes("w:tc", ns))
                            {
                                sb.Append("<td>");
                                foreach (XmlNode p in tc.SelectNodes("w:p", ns))
                                    sb.Append(RenderizarParrafoDocx(p, ns));
                                sb.Append("</td>");
                            }
                            sb.Append("</tr>");
                        }
                        sb.Append("</table>");
                    }
                }
            }
        }

        return "<!DOCTYPE html><html><head><meta charset='utf-8'><style>" +
            "body{margin:0;padding:24px;background:#e2e8f0;font-family:Calibri,Segoe UI,Arial,sans-serif;color:#0f172a;}" +
            ".doc-page{max-width:780px;margin:0 auto;background:#fff;padding:40px 48px;border-radius:8px;box-shadow:0 4px 20px rgba(15,23,42,.1);line-height:1.55;font-size:14px;}" +
            "h1{font-size:20px;color:#0f4c81;margin:14px 0 8px;} h2{font-size:17px;color:#0f4c81;margin:12px 0 6px;} h3{font-size:15px;color:#1e293b;margin:10px 0 4px;}" +
            "p{margin:0 0 8px;min-height:10px;} table{width:100%;border-collapse:collapse;margin:12px 0;font-size:13px;} td{border:1px solid #cbd5e1;padding:6px 9px;vertical-align:top;}" +
            "</style></head><body><div class='doc-page'>" + sb.ToString() + "</div></body></html>";
    }

    private static string RenderizarParrafoDocx(XmlNode p, XmlNamespaceManager ns)
    {
        var pStyle = p.SelectSingleNode("w:pPr/w:pStyle/@w:val", ns);
        string st = pStyle != null ? pStyle.Value : "";
        var jcNode = p.SelectSingleNode("w:pPr/w:jc/@w:val", ns);
        string align = (jcNode != null && (jcNode.Value == "center" || jcNode.Value == "right" || jcNode.Value == "both"))
            ? (" style='text-align:" + (jcNode.Value == "both" ? "justify" : jcNode.Value) + ";'") : "";

        var inner = new StringBuilder();
        foreach (XmlNode r in p.SelectNodes("w:r", ns))
        {
            var txtNodes = r.SelectNodes("w:t|w:br|w:tab", ns);
            if (txtNodes == null || txtNodes.Count == 0) continue;
            bool bold = r.SelectSingleNode("w:rPr/w:b", ns) != null;
            bool ital = r.SelectSingleNode("w:rPr/w:i", ns) != null;
            var seg = new StringBuilder();
            foreach (XmlNode tn in txtNodes)
            {
                if (tn.LocalName == "br") seg.Append("<br/>");
                else if (tn.LocalName == "tab") seg.Append("&nbsp;&nbsp;&nbsp;&nbsp;");
                else seg.Append(HttpUtility.HtmlEncode(tn.InnerText));
            }
            string htmlSeg = seg.ToString();
            if (bold) htmlSeg = "<strong>" + htmlSeg + "</strong>";
            if (ital) htmlSeg = "<em>" + htmlSeg + "</em>";
            inner.Append(htmlSeg);
        }
        string content = inner.Length == 0 ? "&nbsp;" : inner.ToString();
        if (st.StartsWith("Heading1", StringComparison.OrdinalIgnoreCase) || st == "1") return "<h1" + align + ">" + content + "</h1>";
        if (st.StartsWith("Heading2", StringComparison.OrdinalIgnoreCase) || st == "2") return "<h2" + align + ">" + content + "</h2>";
        if (st.StartsWith("Heading3", StringComparison.OrdinalIgnoreCase) || st == "3") return "<h3" + align + ">" + content + "</h3>";
        return "<p" + align + ">" + content + "</p>";
    }

    private static bool SoportaConversionPdf(string accessToken, string raiz, string subRuta)
    {
        try
        {
            string pathEnc = ConstruirRutaGraph(raiz, subRuta);
            string url = "https://graph.microsoft.com/v1.0/me/drive/root:/" + pathEnc + ":/content?format=pdf";
            var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using (var resp = Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead).Result)
            {
                return resp.IsSuccessStatusCode;
            }
        }
        catch
        {
            return false;
        }
    }

    private static void DescargarArchivoComoPdf(HttpContext context, string accessToken, string raiz, string subRuta)
    {
        string pathEnc = ConstruirRutaGraph(raiz, subRuta);
        string url = "https://graph.microsoft.com/v1.0/me/drive/root:/" + pathEnc + ":/content?format=pdf";
        var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        var resp = Http.SendAsync(req, HttpCompletionOption.ResponseHeadersRead).Result;
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("No se pudo convertir el documento a PDF (" + (int)resp.StatusCode + ").");

        string nombrePdf = Path.GetFileNameWithoutExtension(subRuta) + ".pdf";
        context.Response.Clear();
        context.Response.ContentType = "application/pdf";
        context.Response.AddHeader("Content-Disposition", "inline; filename=\"" + nombrePdf.Replace("\"", "") + "\"");
        if (resp.Content.Headers.ContentLength.HasValue)
            context.Response.AddHeader("Content-Length", resp.Content.Headers.ContentLength.Value.ToString());

        using (var s = resp.Content.ReadAsStreamAsync().Result)
        {
            s.CopyTo(context.Response.OutputStream);
        }
        context.Response.Flush();
        context.ApplicationInstance.CompleteRequest();
    }

    private static string ObtenerPreviewUrl(JavaScriptSerializer js, string accessToken, string raiz, string subRuta)
    {
        try
        {
            string pathEnc = ConstruirRutaGraph(raiz, subRuta);
            string url = "https://graph.microsoft.com/v1.0/me/drive/root:/" + pathEnc + ":/preview";
            var req = new HttpRequestMessage(HttpMethod.Post, url);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            req.Content = new StringContent("{}", Encoding.UTF8, "application/json");
            var resp = Http.SendAsync(req).Result;
            if (!resp.IsSuccessStatusCode) return "";
            string raw = resp.Content.ReadAsStringAsync().Result;
            var obj = js.Deserialize<Dictionary<string, object>>(raw);
            return (obj != null && obj.ContainsKey("getUrl")) ? Convert.ToString(obj["getUrl"] ?? "") : "";
        }
        catch
        {
            return "";
        }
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

    private static void RenombrarElemento(string accessToken, string raiz, string subRuta, string nuevoNombre)
    {
        string pathEnc = ConstruirRutaGraph(raiz, subRuta);
        string url = "https://graph.microsoft.com/v1.0/me/drive/root:/" + pathEnc;
        var js = new JavaScriptSerializer();
        string body = js.Serialize(new Dictionary<string, object> { { "name", nuevoNombre } });

        var req = new HttpRequestMessage(new HttpMethod("PATCH"), url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        req.Content = new StringContent(body, Encoding.UTF8, "application/json");
        var resp = Http.SendAsync(req).Result;
        string raw = resp.Content.ReadAsStringAsync().Result;
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("No se pudo cambiar el nombre: " + ExtraerMensajeGraph(raw));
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
