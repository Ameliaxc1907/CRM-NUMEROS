<%@ WebHandler Language="C#" Class="NotionOAuth" %>
<%@ Assembly Name="AspxMvc" %>
<%@ Assembly Name="System.Net.Http, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a" %>

using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;
using AspxMvc.Legal.Datos;

public class NotionOAuth : IHttpHandler, IRequiresSessionState
{
    private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };

    static NotionOAuth()
    {
        try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
    }

    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext context)
    {
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        string op = (context.Request["op"] ?? "estado").Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(context.Request["op"]) && (!string.IsNullOrEmpty(context.Request["code"]) || !string.IsNullOrEmpty(context.Request["error"])))
            op = "callback";
        string usuario = context.Session != null
            ? Convert.ToString(context.Session["userName"] ?? context.Session["usuario"] ?? context.Session["userId"] ?? "").Trim()
            : "";

        if (string.IsNullOrEmpty(usuario))
        {
            if (op == "iniciar" || op == "callback")
            {
                EscribirHtmlPopup(context, false, "Tu sesión expiró. Inicia sesión nuevamente.");
                return;
            }
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.StatusCode = 401;
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión expirada." }));
            return;
        }

        try
        {
            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                NotionSyncService.AsegurarTablaConexionesUsuario(con);

                string clientId = (ConfigurationManager.AppSettings["Notion:OAuthClientId"] ?? "").Trim();
                string clientSecret = (ConfigurationManager.AppSettings["Notion:OAuthClientSecret"] ?? "").Trim();
                bool appConfigurada = !string.IsNullOrEmpty(clientId) && !string.IsNullOrEmpty(clientSecret);
                string redirectUri = ObtenerRedirectUri(context);

                if (op == "estado")
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    var info = LeerEstadoUsuario(con, usuario);
                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        appConfigurada = appConfigurada,
                        redirectUri = redirectUri,
                        conectado = info.Conectado,
                        workspaceName = info.WorkspaceName,
                        ownerEmail = info.OwnerEmail,
                        ownerName = info.OwnerName,
                        databaseIdTareas = info.DatabaseIdTareas,
                        databaseNameTareas = info.DatabaseNameTareas,
                        databaseIdReuniones = info.DatabaseIdReuniones,
                        databaseNameReuniones = info.DatabaseNameReuniones,
                        fecha = info.Fecha
                    }));
                    return;
                }

                if (op == "iniciar")
                {
                    if (!appConfigurada)
                    {
                        EscribirHtmlPopup(context, false, "La integración pública de Notion aún no está configurada en el servidor.");
                        return;
                    }
                    string state = GenerarStateSeguro();
                    context.Session["LegalNotionOAuthState"] = state;
                    string authUrl = "https://api.notion.com/v1/oauth/authorize"
                        + "?client_id=" + Uri.EscapeDataString(clientId)
                        + "&response_type=code"
                        + "&owner=user"
                        + "&redirect_uri=" + Uri.EscapeDataString(redirectUri)
                        + "&state=" + Uri.EscapeDataString(state);
                    context.Response.Redirect(authUrl, false);
                    context.ApplicationInstance.CompleteRequest();
                    return;
                }

                if (op == "callback")
                {
                    string error = (context.Request["error"] ?? "").Trim();
                    if (!string.IsNullOrEmpty(error))
                    {
                        EscribirHtmlPopup(context, false, "No se completó la autorización en Notion.");
                        return;
                    }
                    string code = (context.Request["code"] ?? "").Trim();
                    string state = (context.Request["state"] ?? "").Trim();
                    string expectedState = Convert.ToString(context.Session["LegalNotionOAuthState"] ?? "").Trim();
                    context.Session.Remove("LegalNotionOAuthState");

                    if (string.IsNullOrEmpty(code) || string.IsNullOrEmpty(expectedState) || !string.Equals(state, expectedState, StringComparison.Ordinal))
                    {
                        EscribirHtmlPopup(context, false, "La solicitud de autorización expiró o no es válida. Intenta de nuevo.");
                        return;
                    }

                    var tok = IntercambiarCodePorToken(clientId, clientSecret, code, redirectUri, js);
                    if (tok == null || string.IsNullOrEmpty(tok.AccessToken))
                    {
                        EscribirHtmlPopup(context, false, "No se pudo obtener la autorización de Notion.");
                        return;
                    }

                    var bases = ListarBasesNotion(tok.AccessToken, js);
                    string dbTareasId = "", dbTareasNom = "", dbReuId = "", dbReuNom = "";
                    AutoDetectarBases(bases, out dbTareasId, out dbTareasNom, out dbReuId, out dbReuNom);

                    GuardarConexionUsuario(con, usuario, tok, dbTareasId, dbTareasNom, dbReuId, dbReuNom);
                    EscribirHtmlPopup(context, true, "Notion conectado correctamente: " + (string.IsNullOrEmpty(tok.WorkspaceName) ? "Espacio de trabajo" : tok.WorkspaceName));
                    return;
                }

                if (op == "bases")
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    var info = LeerEstadoUsuario(con, usuario);
                    if (!info.Conectado || string.IsNullOrEmpty(info.AccessToken))
                    {
                        context.Response.Write(js.Serialize(new { success = false, error = "Primero conecta tu cuenta de Notion." }));
                        return;
                    }
                    var bases = ListarBasesNotion(info.AccessToken, js);
                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        bases = bases,
                        databaseIdTareas = info.DatabaseIdTareas,
                        databaseIdReuniones = info.DatabaseIdReuniones
                    }));
                    return;
                }

                if (op == "guardar_bases")
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    string dbTareasId = (context.Request["databaseIdTareas"] ?? "").Trim();
                    string dbTareasNom = (context.Request["databaseNameTareas"] ?? "").Trim();
                    string dbReuId = (context.Request["databaseIdReuniones"] ?? "").Trim();
                    string dbReuNom = (context.Request["databaseNameReuniones"] ?? "").Trim();

                    using (var cmd = new SqlCommand(@"
                        UPDATE dbo.Legal_NotionConexionesUsuario
                        SET DatabaseIdTareas = @DT, DatabaseNameTareas = @NT,
                            DatabaseIdReuniones = @DR, DatabaseNameReuniones = @NR,
                            FechaActualizacion = GETDATE()
                        WHERE Usuario = @U;", con))
                    {
                        cmd.Parameters.AddWithValue("@DT", dbTareasId);
                        cmd.Parameters.AddWithValue("@NT", dbTareasNom);
                        cmd.Parameters.AddWithValue("@DR", dbReuId);
                        cmd.Parameters.AddWithValue("@NR", dbReuNom);
                        cmd.Parameters.AddWithValue("@U", usuario);
                        cmd.ExecuteNonQuery();
                    }
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                if (op == "desconectar")
                {
                    context.Response.ContentType = "application/json; charset=utf-8";
                    using (var cmd = new SqlCommand("DELETE FROM dbo.Legal_NotionConexionesUsuario WHERE Usuario = @U;", con))
                    {
                        cmd.Parameters.AddWithValue("@U", usuario);
                        cmd.ExecuteNonQuery();
                    }
                    context.Response.Write(js.Serialize(new { success = true }));
                    return;
                }

                context.Response.ContentType = "application/json; charset=utf-8";
                context.Response.StatusCode = 400;
                context.Response.Write(js.Serialize(new { success = false, error = "Operación no válida." }));
            }
        }
        catch (Exception ex)
        {
            if (op == "iniciar" || op == "callback")
            {
                EscribirHtmlPopup(context, false, "No se pudo completar la conexión con Notion.");
                return;
            }
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = "No se pudo procesar la operación de Notion." }));
            System.Diagnostics.Trace.TraceWarning("NotionOAuth error: " + ex.Message);
        }
    }

    private sealed class TokenResult
    {
        public string AccessToken;
        public string WorkspaceId;
        public string WorkspaceName;
        public string BotId;
        public string OwnerName;
        public string OwnerEmail;
    }

    private sealed class EstadoUsuario
    {
        public bool Conectado;
        public string AccessToken;
        public string WorkspaceName;
        public string OwnerEmail;
        public string OwnerName;
        public string DatabaseIdTareas;
        public string DatabaseNameTareas;
        public string DatabaseIdReuniones;
        public string DatabaseNameReuniones;
        public string Fecha;
    }

    private static string ObtenerRedirectUri(HttpContext context)
    {
        string cfg = (ConfigurationManager.AppSettings["Notion:RedirectUri"] ?? "").Trim();
        if (!string.IsNullOrEmpty(cfg)) return cfg;
        Uri url = context.Request.Url;
        string scheme = url.Scheme;
        string forwardedProto = (context.Request.Headers["X-Forwarded-Proto"] ?? "").Trim();
        if (!string.IsNullOrEmpty(forwardedProto)) scheme = forwardedProto;
        else if (!url.IsLoopback) scheme = "https";
        string port = url.IsDefaultPort ? "" : (":" + url.Port);
        string appPath = VirtualPathUtility.ToAbsolute("~/Legal/NotionOAuth.ashx");
        return scheme + "://" + url.Host + port + appPath + "?op=callback";
    }

    private static string GenerarStateSeguro()
    {
        byte[] b = new byte[24];
        using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(b);
        return Convert.ToBase64String(b).Replace("+", "-").Replace("/", "_").TrimEnd('=');
    }

    private static TokenResult IntercambiarCodePorToken(string clientId, string clientSecret, string code, string redirectUri, JavaScriptSerializer js)
    {
        string basic = Convert.ToBase64String(Encoding.UTF8.GetBytes(clientId + ":" + clientSecret));
        string body = js.Serialize(new { grant_type = "authorization_code", code = code, redirect_uri = redirectUri });
        using (var req = new HttpRequestMessage(HttpMethod.Post, "https://api.notion.com/v1/oauth/token"))
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);
            req.Content = new StringContent(body, Encoding.UTF8, "application/json");
            var res = Http.SendAsync(req).GetAwaiter().GetResult();
            string raw = res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            if (!res.IsSuccessStatusCode) return null;
            var d = js.Deserialize<Dictionary<string, object>>(raw);
            if (d == null) return null;
            var r = new TokenResult
            {
                AccessToken = Texto(d, "access_token"),
                WorkspaceId = Texto(d, "workspace_id"),
                WorkspaceName = Texto(d, "workspace_name"),
                BotId = Texto(d, "bot_id")
            };
            var owner = d.ContainsKey("owner") ? d["owner"] as Dictionary<string, object> : null;
            var user = (owner != null && owner.ContainsKey("user")) ? owner["user"] as Dictionary<string, object> : null;
            if (user != null)
            {
                r.OwnerName = Texto(user, "name");
                var person = user.ContainsKey("person") ? user["person"] as Dictionary<string, object> : null;
                if (person != null) r.OwnerEmail = Texto(person, "email");
            }
            return r;
        }
    }

    private static List<Dictionary<string, string>> ListarBasesNotion(string token, JavaScriptSerializer js)
    {
        var lista = new List<Dictionary<string, string>>();
        try
        {
            string body = "{\"filter\":{\"value\":\"database\",\"property\":\"object\"},\"page_size\":50}";
            using (var req = new HttpRequestMessage(HttpMethod.Post, "https://api.notion.com/v1/search"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                req.Headers.Add("Notion-Version", "2022-06-28");
                req.Content = new StringContent(body, Encoding.UTF8, "application/json");
                var res = Http.SendAsync(req).GetAwaiter().GetResult();
                if (!res.IsSuccessStatusCode) return lista;
                string raw = res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                var d = js.Deserialize<Dictionary<string, object>>(raw);
                var results = (d != null && d.ContainsKey("results")) ? d["results"] as ArrayList : null;
                if (results == null) return lista;
                foreach (object itemObj in results)
                {
                    var item = itemObj as Dictionary<string, object>;
                    if (item == null) continue;
                    string id = Texto(item, "id");
                    string title = ExtraerTituloDatabase(item);
                    if (!string.IsNullOrEmpty(id))
                    {
                        lista.Add(new Dictionary<string, string>
                        {
                            { "id", id },
                            { "title", string.IsNullOrEmpty(title) ? ("Base " + id.Substring(0, Math.Min(8, id.Length))) : title }
                        });
                    }
                }
            }
        }
        catch { }
        return lista;
    }

    private static string ExtraerTituloDatabase(Dictionary<string, object> db)
    {
        var arr = db.ContainsKey("title") ? db["title"] as ArrayList : null;
        if (arr == null) return "";
        var sb = new StringBuilder();
        foreach (object o in arr)
        {
            var part = o as Dictionary<string, object>;
            if (part != null) sb.Append(Texto(part, "plain_text"));
        }
        return sb.ToString().Trim();
    }

    private static void AutoDetectarBases(List<Dictionary<string, string>> bases, out string dbTId, out string dbTNom, out string dbRId, out string dbRNom)
    {
        dbTId = ""; dbTNom = ""; dbRId = ""; dbRNom = "";
        foreach (var b in bases)
        {
            string t = (b["title"] ?? "").ToLowerInvariant();
            if (string.IsNullOrEmpty(dbTId) && (t.Contains("tarea") || t.Contains("task") || t.Contains("pendiente")))
            {
                dbTId = b["id"]; dbTNom = b["title"];
            }
            if (string.IsNullOrEmpty(dbRId) && (t.Contains("reuni") || t.Contains("meeting") || t.Contains("evento") || t.Contains("calend")))
            {
                dbRId = b["id"]; dbRNom = b["title"];
            }
        }
        if (string.IsNullOrEmpty(dbTId) && bases.Count > 0)
        {
            dbTId = bases[0]["id"]; dbTNom = bases[0]["title"];
        }
    }

    private static void GuardarConexionUsuario(SqlConnection con, string usuario, TokenResult tok, string dtId, string dtNom, string drId, string drNom)
    {
        using (var cmd = new SqlCommand(@"
            IF EXISTS (SELECT 1 FROM dbo.Legal_NotionConexionesUsuario WHERE Usuario = @U)
                UPDATE dbo.Legal_NotionConexionesUsuario
                SET AccessToken = @Tok, WorkspaceId = @WId, WorkspaceName = @WNom, BotId = @Bot,
                    OwnerEmail = @Mail, OwnerName = @Nom,
                    DatabaseIdTareas = CASE WHEN NULLIF(@DT,'') IS NOT NULL THEN @DT ELSE DatabaseIdTareas END,
                    DatabaseNameTareas = CASE WHEN NULLIF(@NT,'') IS NOT NULL THEN @NT ELSE DatabaseNameTareas END,
                    DatabaseIdReuniones = CASE WHEN NULLIF(@DR,'') IS NOT NULL THEN @DR ELSE DatabaseIdReuniones END,
                    DatabaseNameReuniones = CASE WHEN NULLIF(@NR,'') IS NOT NULL THEN @NR ELSE DatabaseNameReuniones END,
                    FechaActualizacion = GETDATE()
                WHERE Usuario = @U;
            ELSE
                INSERT INTO dbo.Legal_NotionConexionesUsuario
                    (Usuario, AccessToken, WorkspaceId, WorkspaceName, BotId, OwnerEmail, OwnerName, DatabaseIdTareas, DatabaseNameTareas, DatabaseIdReuniones, DatabaseNameReuniones)
                VALUES
                    (@U, @Tok, @WId, @WNom, @Bot, @Mail, @Nom, @DT, @NT, @DR, @NR);", con))
        {
            cmd.Parameters.AddWithValue("@U", usuario);
            cmd.Parameters.AddWithValue("@Tok", tok.AccessToken);
            cmd.Parameters.AddWithValue("@WId", tok.WorkspaceId ?? "");
            cmd.Parameters.AddWithValue("@WNom", tok.WorkspaceName ?? "");
            cmd.Parameters.AddWithValue("@Bot", tok.BotId ?? "");
            cmd.Parameters.AddWithValue("@Mail", tok.OwnerEmail ?? "");
            cmd.Parameters.AddWithValue("@Nom", tok.OwnerName ?? "");
            cmd.Parameters.AddWithValue("@DT", dtId ?? "");
            cmd.Parameters.AddWithValue("@NT", dtNom ?? "");
            cmd.Parameters.AddWithValue("@DR", drId ?? "");
            cmd.Parameters.AddWithValue("@NR", drNom ?? "");
            cmd.ExecuteNonQuery();
        }
    }

    private static EstadoUsuario LeerEstadoUsuario(SqlConnection con, string usuario)
    {
        var e = new EstadoUsuario();
        using (var cmd = new SqlCommand(@"
            SELECT TOP 1 AccessToken, ISNULL(WorkspaceName,''), ISNULL(OwnerEmail,''), ISNULL(OwnerName,''),
                   ISNULL(DatabaseIdTareas,''), ISNULL(DatabaseNameTareas,''),
                   ISNULL(DatabaseIdReuniones,''), ISNULL(DatabaseNameReuniones,''),
                   CONVERT(VARCHAR(16), FechaActualizacion, 120)
            FROM dbo.Legal_NotionConexionesUsuario
            WHERE Usuario = @U;", con))
        {
            cmd.Parameters.AddWithValue("@U", usuario);
            using (var rd = cmd.ExecuteReader())
            {
                if (rd.Read())
                {
                    e.Conectado = true;
                    e.AccessToken = rd.GetString(0);
                    e.WorkspaceName = rd.GetString(1);
                    e.OwnerEmail = rd.GetString(2);
                    e.OwnerName = rd.GetString(3);
                    e.DatabaseIdTareas = rd.GetString(4);
                    e.DatabaseNameTareas = rd.GetString(5);
                    e.DatabaseIdReuniones = rd.GetString(6);
                    e.DatabaseNameReuniones = rd.GetString(7);
                    e.Fecha = rd.GetString(8);
                }
            }
        }
        return e;
    }

    private static string Texto(Dictionary<string, object> d, string k)
    {
        if (d == null || !d.ContainsKey(k) || d[k] == null) return "";
        return Convert.ToString(d[k]).Trim();
    }

    private static void EscribirHtmlPopup(HttpContext context, bool ok, string mensaje)
    {
        context.Response.ContentType = "text/html; charset=utf-8";
        string msgJs = HttpUtility.JavaScriptStringEncode(mensaje ?? "");
        string msgHtml = HttpUtility.HtmlEncode(mensaje ?? "");
        string okJs = ok ? "true" : "false";
        context.Response.Write(
            "<!DOCTYPE html><html><head><meta charset='utf-8'><title>Notion OAuth</title>" +
            "<style>body{font-family:Inter,Segoe UI,sans-serif;background:#faf8f4;color:#0f2744;display:flex;align-items:center;justify-content:center;min-height:100vh;margin:0;padding:24px;text-align:center}.box{background:#fff;border:1px solid #e6dfd0;border-radius:16px;padding:24px 28px;max-width:420px;box-shadow:0 12px 32px rgba(15,39,68,.08)}h3{margin:0 0 8px}p{margin:0;color:#475569;font-size:14px}</style>" +
            "</head><body><div class='box'><h3>" + (ok ? "Notion conectado" : "No se pudo conectar") + "</h3><p>" + msgHtml + "</p></div>" +
            "<script>try{if(window.opener){window.opener.postMessage({type:'legal-notion-oauth-done',ok:" + okJs + ",mensaje:'" + msgJs + "'},'*');}}catch(e){}setTimeout(function(){try{window.close();}catch(e){}},1200);</script>" +
            "</body></html>");
    }
}
