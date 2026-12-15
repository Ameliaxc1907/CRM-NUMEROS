<%@ WebHandler Language="C#" Class="CalendarioSyncOAuth" %>
<%@ Assembly Name="AspxMvc" %>
<%@ Assembly Name="System.Net.Http, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b03f5f7f11d50a3a" %>

using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using AspxMvc.Legal.Datos;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

public class CalendarioSyncOAuth : IHttpHandler, IRequiresSessionState
{
    private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };

    static CalendarioSyncOAuth()
    {
        try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }
    }

    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.TrySkipIisCustomErrors = true;
        context.Response.SuppressFormsAuthenticationRedirect = true;
        var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        string usuario = context.Session != null
            ? Convert.ToString(context.Session["userName"] ?? context.Session["usuario"] ?? context.Session["userId"] ?? "").Trim()
            : "";

        if (string.IsNullOrEmpty(usuario))
        {
            context.Response.StatusCode = 401;
            context.Response.Write(js.Serialize(new { success = false, error = "Sesión expirada." }));
            return;
        }

        string op = (context.Request["op"] ?? "sync").Trim().ToLowerInvariant();
        try
        {
            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                var cuentas = ObtenerCuentasActivas(con, usuario);
                if (cuentas.Count == 0)
                {
                    context.Response.Write(js.Serialize(new
                    {
                        success = false,
                        sinCuenta = true,
                        error = "No tienes una cuenta de Google o Microsoft 365 vinculada. Vincúlala desde Inicio → Perfil → Vincular cuenta."
                    }));
                    return;
                }

                if (op == "push_uno")
                {
                    int idEv = 0;
                    int.TryParse(context.Request["idEvento"], out idEv);
                    if (idEv <= 0)
                    {
                        context.Response.Write(js.Serialize(new { success = true, enviados = 0 }));
                        return;
                    }
                    int env = 0;
                    foreach (var cta in cuentas)
                    {
                        string tok = AsegurarToken(con, cta, js);
                        if (PushEventoUnico(con, cta, tok, idEv, js)) env++;
                    }
                    context.Response.Write(js.Serialize(new { success = true, enviados = env }));
                    return;
                }

                if (op == "sync")
                {
                    int enviados = 0, importados = 0;
                    foreach (var cta in cuentas)
                    {
                        string tok = AsegurarToken(con, cta, js);
                        enviados += PushEventosPendientes(con, cta, tok, js);
                        importados += PullEventosExternos(con, cta, tok, js);
                    }
                    context.Response.Write(js.Serialize(new
                    {
                        success = true,
                        enviados = enviados,
                        importados = importados,
                        mensaje = "Sincronización completada: " + enviados + " enviados y " + importados + " importados."
                    }));
                    return;
                }

                throw new InvalidOperationException("Operación no válida.");
            }
        }
        catch (Exception ex)
        {
            context.Response.StatusCode = 500;
            context.Response.Write(js.Serialize(new { success = false, error = ex.Message }));
        }
    }

    private sealed class CuentaOAuth
    {
        public string UsuarioLogin { get; set; }
        public string Proveedor { get; set; }
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
        public DateTime ExpiraUtc { get; set; }
    }

    private static string ExtraerErrorApi(HttpResponseMessage resp, JavaScriptSerializer js)
    {
        try
        {
            string raw = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            var obj = js.Deserialize<Dictionary<string, object>>(raw);
            if (obj != null && obj.ContainsKey("error"))
            {
                var errObj = obj["error"] as Dictionary<string, object>;
                if (errObj != null && errObj.ContainsKey("message"))
                    return Convert.ToString(errObj["message"]);
                return Convert.ToString(obj["error"]);
            }
            return string.IsNullOrWhiteSpace(raw) ? resp.ReasonPhrase : raw;
        }
        catch { return resp.ReasonPhrase ?? "Error HTTP"; }
    }

    private static string ProtegerTokenPersonal(string plain)
    {
        if (string.IsNullOrEmpty(plain)) return "";
        byte[] prot = System.Web.Security.MachineKey.Protect(Encoding.UTF8.GetBytes(plain), "Legal.Personal.OAuthToken");
        return "ENC:" + HttpServerUtility.UrlTokenEncode(prot);
    }

    private static string DesprotegerTokenPersonal(string val)
    {
        if (string.IsNullOrEmpty(val)) return "";
        if (!val.StartsWith("ENC:", StringComparison.Ordinal)) return val;
        try
        {
            byte[] prot = HttpServerUtility.UrlTokenDecode(val.Substring(4));
            if (prot == null || prot.Length == 0) return "";
            return Encoding.UTF8.GetString(System.Web.Security.MachineKey.Unprotect(prot, "Legal.Personal.OAuthToken"));
        }
        catch { return ""; }
    }

    private static List<CuentaOAuth> ObtenerCuentasActivas(SqlConnection con, string usuario)
    {
        var list = new List<CuentaOAuth>();
        if (new SqlCommand("SELECT OBJECT_ID('dbo.LegalCuentasOAuth','U')", con).ExecuteScalar() == DBNull.Value)
            return list;
        using (var cmd = new SqlCommand(@"
            SELECT UsuarioLogin, Proveedor, ISNULL(AccessToken,''), ISNULL(RefreshToken,''), ISNULL(ExpiraUtc,'2000-01-01')
            FROM dbo.LegalCuentasOAuth
            WHERE UsuarioLogin = @U AND ISNULL(Activo,0) = 1 AND ISNULL(AccessToken,'') <> ''", con))
        {
            cmd.Parameters.AddWithValue("@U", usuario);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    string acc = DesprotegerTokenPersonal(r.GetString(2));
                    if (string.IsNullOrEmpty(acc)) continue;
                    list.Add(new CuentaOAuth
                    {
                        UsuarioLogin = r.GetString(0),
                        Proveedor = r.GetString(1).ToUpperInvariant(),
                        AccessToken = acc,
                        RefreshToken = DesprotegerTokenPersonal(r.GetString(3)),
                        ExpiraUtc = r.GetDateTime(4)
                    });
                }
            }
        }
        return list;
    }

    private static string AsegurarToken(SqlConnection con, CuentaOAuth cta, JavaScriptSerializer js)
    {
        if (cta.ExpiraUtc > DateTime.UtcNow.AddMinutes(2) || string.IsNullOrWhiteSpace(cta.RefreshToken))
            return cta.AccessToken;

        string tokUrl, cid, csec;
        if (cta.Proveedor == "GOOGLE")
        {
            tokUrl = "https://oauth2.googleapis.com/token";
            cid = (ConfigurationManager.AppSettings["OAuth:GoogleClientId"] ?? "").Trim();
            csec = (ConfigurationManager.AppSettings["OAuth:GoogleClientSecret"] ?? "").Trim();
        }
        else
        {
            string ten = (ConfigurationManager.AppSettings["OAuth:MicrosoftTenantId"] ?? "common").Trim();
            if (string.IsNullOrEmpty(ten)) ten = "common";
            tokUrl = "https://login.microsoftonline.com/" + Uri.EscapeDataString(ten) + "/oauth2/v2.0/token";
            cid = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientId"] ?? "").Trim();
            csec = (ConfigurationManager.AppSettings["OAuth:MicrosoftClientSecret"] ?? "").Trim();
        }
        if (string.IsNullOrEmpty(cid) || string.IsNullOrEmpty(csec)) return cta.AccessToken;

        var form = new FormUrlEncodedContent(new[]
        {
            new KeyValuePair<string, string>("client_id", cid),
            new KeyValuePair<string, string>("client_secret", csec),
            new KeyValuePair<string, string>("refresh_token", cta.RefreshToken),
            new KeyValuePair<string, string>("grant_type", "refresh_token")
        });
        var resp = Http.PostAsync(tokUrl, form).GetAwaiter().GetResult();
        if (!resp.IsSuccessStatusCode) return cta.AccessToken;
        var tok = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
        if (tok == null || !tok.ContainsKey("access_token")) return cta.AccessToken;

        cta.AccessToken = Convert.ToString(tok["access_token"]);
        int exp = tok.ContainsKey("expires_in") ? Convert.ToInt32(tok["expires_in"]) : 3600;
        cta.ExpiraUtc = DateTime.UtcNow.AddSeconds(Math.Max(60, exp));
        using (var cmd = new SqlCommand("UPDATE dbo.LegalCuentasOAuth SET AccessToken=@A, ExpiraUtc=@E WHERE UsuarioLogin=@U AND Proveedor=@P", con))
        {
            cmd.Parameters.AddWithValue("@A", ProtegerTokenPersonal(cta.AccessToken));
            cmd.Parameters.AddWithValue("@E", cta.ExpiraUtc);
            cmd.Parameters.AddWithValue("@U", cta.UsuarioLogin);
            cmd.Parameters.AddWithValue("@P", cta.Proveedor);
            cmd.ExecuteNonQuery();
        }
        return cta.AccessToken;
    }

    private sealed class EvLocal
    {
        public int Id { get; set; }
        public string Titulo { get; set; }
        public string Tipo { get; set; }
        public string CodigoExp { get; set; }
        public DateTime Fecha { get; set; }
        public string HoraIni { get; set; }
        public string HoraFin { get; set; }
        public string Zona { get; set; }
        public string Enlace { get; set; }
        public string GoogleId { get; set; }
        public string OutlookId { get; set; }
    }

    private static List<EvLocal> LeerEventosLocales(SqlConnection con, int? soloId, string campoNulo)
    {
        var list = new List<EvLocal>();
        string where = soloId.HasValue
            ? "IdEvento = @Id"
            : ("FechaEvento >= DATEADD(DAY, -1, CAST(DATEADD(HOUR, -5, GETUTCDATE()) AS DATE)) AND UPPER(ISNULL(EstadoEvento,'')) NOT IN ('CUMPLIDO','CANCELADO') AND ISNULL(" + campoNulo + ",'') = ''");

        string sql = @"
            SELECT TOP 25 IdEvento, ISNULL(Titulo,''), ISNULL(TipoActuacion,''), ISNULL(CodigoExpediente,''),
                   FechaEvento,
                   ISNULL(HoraInicioTexto, RIGHT('0' + CAST(ISNULL(HoraInicio,9) AS VARCHAR(2)), 2) + ':00'),
                   ISNULL(HoraFinTexto, RIGHT('0' + CAST(ISNULL(HoraFin,10) AS VARCHAR(2)), 2) + ':00'),
                   ISNULL(ZonaHoraria,'America/Guayaquil'), ISNULL(EnlaceODireccion,''),
                   ISNULL(GoogleEventId,''), ISNULL(OutlookEventId,'')
            FROM dbo.Legal_CalendarioEventos
            WHERE " + where + " ORDER BY FechaEvento ASC";

        using (var cmd = new SqlCommand(sql, con))
        {
            if (soloId.HasValue) cmd.Parameters.AddWithValue("@Id", soloId.Value);
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                {
                    list.Add(new EvLocal
                    {
                        Id = r.GetInt32(0),
                        Titulo = r.GetString(1),
                        Tipo = r.GetString(2),
                        CodigoExp = r.GetString(3),
                        Fecha = r.GetDateTime(4).Date,
                        HoraIni = NormalizarHora(r.GetString(5), "09:00"),
                        HoraFin = NormalizarHora(r.GetString(6), "10:00"),
                        Zona = string.IsNullOrWhiteSpace(r.GetString(7)) ? "America/Guayaquil" : r.GetString(7),
                        Enlace = r.GetString(8),
                        GoogleId = r.GetString(9),
                        OutlookId = r.GetString(10)
                    });
                }
            }
        }
        return list;
    }

    private static string NormalizarHora(string h, string def)
    {
        DateTime dt;
        if (DateTime.TryParseExact((h ?? "").Trim(), new[] { "H:mm", "HH:mm", "HH:mm:ss" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
            return dt.ToString("HH:mm");
        return def;
    }

    private static bool PushEventoUnico(SqlConnection con, CuentaOAuth cta, string tok, int idEv, JavaScriptSerializer js)
    {
        var evs = LeerEventosLocales(con, idEv, "GoogleEventId");
        if (evs.Count == 0) return false;
        return EnviarEventoExterno(con, cta, tok, evs[0], js);
    }

    private static int PushEventosPendientes(SqlConnection con, CuentaOAuth cta, string tok, JavaScriptSerializer js)
    {
        string col = cta.Proveedor == "GOOGLE" ? "GoogleEventId" : "OutlookEventId";
        var evs = LeerEventosLocales(con, null, col);
        int cnt = 0;
        foreach (var ev in evs)
        {
            if (EnviarEventoExterno(con, cta, tok, ev, js)) cnt++;
        }
        return cnt;
    }

    private static bool EnviarEventoExterno(SqlConnection con, CuentaOAuth cta, string tok, EvLocal ev, JavaScriptSerializer js)
    {
        string iniIso = ev.Fecha.ToString("yyyy-MM-dd") + "T" + ev.HoraIni + ":00";
        string finIso = ev.Fecha.ToString("yyyy-MM-dd") + "T" + ev.HoraFin + ":00";
        if (string.CompareOrdinal(finIso, iniIso) <= 0)
            finIso = ev.Fecha.ToString("yyyy-MM-dd") + "T23:59:00";

        string desc = "Números - Asesoría Legal y Tributaria" +
            (string.IsNullOrEmpty(ev.CodigoExp) ? "" : ("\nExpediente: " + ev.CodigoExp)) +
            (string.IsNullOrEmpty(ev.Tipo) ? "" : ("\nTipo: " + ev.Tipo)) +
            (string.IsNullOrEmpty(ev.Enlace) ? "" : ("\nEnlace/Lugar: " + ev.Enlace));

        if (cta.Proveedor == "GOOGLE")
        {
            var bodyObj = new
            {
                summary = (string.IsNullOrEmpty(ev.CodigoExp) ? "" : ("[" + ev.CodigoExp + "] ")) + ev.Titulo,
                description = desc,
                location = ev.Enlace,
                start = new { dateTime = iniIso, timeZone = ev.Zona },
                end = new { dateTime = finIso, timeZone = ev.Zona }
            };
            bool esUpdate = !string.IsNullOrEmpty(ev.GoogleId);
            string url = esUpdate
                ? ("https://www.googleapis.com/calendar/v3/calendars/primary/events/" + Uri.EscapeDataString(ev.GoogleId))
                : "https://www.googleapis.com/calendar/v3/calendars/primary/events";
            var method = esUpdate ? new HttpMethod("PATCH") : HttpMethod.Post;
            using (var req = new HttpRequestMessage(method, url))
            {
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tok);
                req.Content = new StringContent(js.Serialize(bodyObj), Encoding.UTF8, "application/json");
                var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode)
                    throw new InvalidOperationException("Google Calendar (" + (int)resp.StatusCode + "): " + ExtraerErrorApi(resp, js));
                if (!esUpdate)
                {
                    var resObj = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                    string gid = (resObj != null && resObj.ContainsKey("id")) ? Convert.ToString(resObj["id"]) : "";
                    if (!string.IsNullOrEmpty(gid))
                    {
                        using (var cmd = new SqlCommand("UPDATE dbo.Legal_CalendarioEventos SET GoogleEventId=@G WHERE IdEvento=@Id", con))
                        {
                            cmd.Parameters.AddWithValue("@G", gid);
                            cmd.Parameters.AddWithValue("@Id", ev.Id);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                return true;
            }
        }
        else
        {
            var bodyObj = new
            {
                subject = (string.IsNullOrEmpty(ev.CodigoExp) ? "" : ("[" + ev.CodigoExp + "] ")) + ev.Titulo,
                body = new { contentType = "Text", content = desc },
                start = new { dateTime = iniIso, timeZone = "SA Pacific Standard Time" },
                end = new { dateTime = finIso, timeZone = "SA Pacific Standard Time" },
                location = new { displayName = ev.Enlace }
            };
            bool esUpdate = !string.IsNullOrEmpty(ev.OutlookId);
            string url = esUpdate
                ? ("https://graph.microsoft.com/v1.0/me/events/" + Uri.EscapeDataString(ev.OutlookId))
                : "https://graph.microsoft.com/v1.0/me/events";
            var method = esUpdate ? new HttpMethod("PATCH") : HttpMethod.Post;
            using (var req = new HttpRequestMessage(method, url))
            {
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tok);
                req.Content = new StringContent(js.Serialize(bodyObj), Encoding.UTF8, "application/json");
                var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode)
                    throw new InvalidOperationException("Google Calendar (" + (int)resp.StatusCode + "): " + ExtraerErrorApi(resp, js));
                if (!esUpdate)
                {
                    var resObj = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                    string oid = (resObj != null && resObj.ContainsKey("id")) ? Convert.ToString(resObj["id"]) : "";
                    if (!string.IsNullOrEmpty(oid))
                    {
                        using (var cmd = new SqlCommand("UPDATE dbo.Legal_CalendarioEventos SET OutlookEventId=@O WHERE IdEvento=@Id", con))
                        {
                            cmd.Parameters.AddWithValue("@O", oid);
                            cmd.Parameters.AddWithValue("@Id", ev.Id);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                return true;
            }
        }
    }

    private static int PullEventosExternos(SqlConnection con, CuentaOAuth cta, string tok, JavaScriptSerializer js)
    {
        DateTime hoy = DateTime.UtcNow.AddHours(-5).Date;
        string tMin = hoy.ToString("yyyy-MM-dd") + "T00:00:00-05:00";
        string tMax = hoy.AddDays(30).ToString("yyyy-MM-dd") + "T23:59:59-05:00";
        int imp = 0;

        int defTit = 1, defSup = 2;
        using (var cmdDef = new SqlCommand("SELECT TOP 1 IdResponsableTitular, IdResponsableSuplente FROM dbo.Legal_CalendarioEventos ORDER BY IdEvento DESC", con))
        using (var rd = cmdDef.ExecuteReader()) { if (rd.Read()) { defTit = rd.GetInt32(0); defSup = rd.GetInt32(1); } }

        if (cta.Proveedor == "GOOGLE")
        {
            string url = "https://www.googleapis.com/calendar/v3/calendars/primary/events?singleEvents=true&orderBy=startTime&maxResults=30&timeMin=" +
                Uri.EscapeDataString(tMin) + "&timeMax=" + Uri.EscapeDataString(tMax);
            using (var req = new HttpRequestMessage(HttpMethod.Get, url))
            {
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tok);
                var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode)
                    throw new InvalidOperationException("Google Calendar (" + (int)resp.StatusCode + "): " + ExtraerErrorApi(resp, js));
                var obj = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                if (obj == null || !obj.ContainsKey("items") || !(obj["items"] is ArrayList)) return 0;

                foreach (Dictionary<string, object> it in (ArrayList)obj["items"])
                {
                    string gid = it.ContainsKey("id") ? Convert.ToString(it["id"] ?? "") : "";
                    string tit = it.ContainsKey("summary") ? Convert.ToString(it["summary"] ?? "").Trim() : "";
                    if (string.IsNullOrEmpty(gid) || string.IsNullOrEmpty(tit)) continue;

                    using (var chk = new SqlCommand("SELECT COUNT(*) FROM dbo.Legal_CalendarioEventos WHERE GoogleEventId = @G", con))
                    {
                        chk.Parameters.AddWithValue("@G", gid);
                        if (Convert.ToInt32(chk.ExecuteScalar()) > 0) continue;
                    }

                    DateTime fEv = hoy;
                    string hIni = "09:00", hFin = "10:00";
                    var st = it.ContainsKey("start") ? it["start"] as Dictionary<string, object> : null;
                    var en = it.ContainsKey("end") ? it["end"] as Dictionary<string, object> : null;
                    string stStr = (st != null && st.ContainsKey("dateTime")) ? Convert.ToString(st["dateTime"])
                                 : ((st != null && st.ContainsKey("date")) ? Convert.ToString(st["date"]) : "");
                    string enStr = (en != null && en.ContainsKey("dateTime")) ? Convert.ToString(en["dateTime"]) : "";
                    DateTime d1, d2;
                    if (DateTime.TryParse(stStr, out d1))
                    {
                        fEv = d1.Date;
                        if (stStr.Contains("T")) hIni = d1.ToString("HH:mm");
                    }
                    if (DateTime.TryParse(enStr, out d2) && enStr.Contains("T")) hFin = d2.ToString("HH:mm");

                    string loc = it.ContainsKey("location") ? Convert.ToString(it["location"] ?? "") : "";
                    string mod = loc.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? "VIRTUAL" : "PRESENCIAL";
                    using (var ins = new SqlCommand(@"
                        INSERT INTO dbo.Legal_CalendarioEventos (Titulo, TipoActuacion, CodigoPais, ZonaHoraria, FechaEvento, HoraInicio, HoraFin, HoraInicioTexto, HoraFinTexto, ConfirmadoPorAbogada, IdResponsableTitular, IdResponsableSuplente, Modalidad, EnlaceODireccion, EstadoEvento, GoogleEventId)
                        VALUES (@Tit, 'REUNION', 'EC', 'America/Guayaquil', @Fec, @Hi, @Hf, @HiT, @HfT, 1, @T, @S, @Mod, @Enl, 'PENDIENTE', @Gid)", con))
                    {
                        ins.Parameters.AddWithValue("@Tit", tit.Length > 180 ? tit.Substring(0, 180) : tit);
                        ins.Parameters.AddWithValue("@Fec", fEv);
                        ins.Parameters.AddWithValue("@Hi", int.Parse(hIni.Substring(0, 2)));
                        ins.Parameters.AddWithValue("@Hf", int.Parse(hFin.Substring(0, 2)));
                        ins.Parameters.AddWithValue("@HiT", hIni);
                        ins.Parameters.AddWithValue("@HfT", hFin);
                        ins.Parameters.AddWithValue("@T", defTit);
                        ins.Parameters.AddWithValue("@S", defSup);
                        ins.Parameters.AddWithValue("@Mod", mod);
                        ins.Parameters.AddWithValue("@Enl", loc);
                        ins.Parameters.AddWithValue("@Gid", gid);
                        ins.ExecuteNonQuery();
                    }
                    imp++;
                }
            }
        }
        else
        {
            string url = "https://graph.microsoft.com/v1.0/me/calendarview?startDateTime=" + Uri.EscapeDataString(tMin) + "&endDateTime=" + Uri.EscapeDataString(tMax) + "&$top=30";
            using (var req = new HttpRequestMessage(HttpMethod.Get, url))
            {
                req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", tok);
                var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode)
                    throw new InvalidOperationException("Google Calendar (" + (int)resp.StatusCode + "): " + ExtraerErrorApi(resp, js));
                var obj = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                if (obj == null || !obj.ContainsKey("value") || !(obj["value"] is ArrayList)) return 0;

                foreach (Dictionary<string, object> it in (ArrayList)obj["value"])
                {
                    string oid = it.ContainsKey("id") ? Convert.ToString(it["id"] ?? "") : "";
                    string tit = it.ContainsKey("subject") ? Convert.ToString(it["subject"] ?? "").Trim() : "";
                    if (string.IsNullOrEmpty(oid) || string.IsNullOrEmpty(tit)) continue;

                    using (var chk = new SqlCommand("SELECT COUNT(*) FROM dbo.Legal_CalendarioEventos WHERE OutlookEventId = @O", con))
                    {
                        chk.Parameters.AddWithValue("@O", oid);
                        if (Convert.ToInt32(chk.ExecuteScalar()) > 0) continue;
                    }

                    DateTime fEv = hoy;
                    string hIni = "09:00", hFin = "10:00";
                    var st = it.ContainsKey("start") ? it["start"] as Dictionary<string, object> : null;
                    var en = it.ContainsKey("end") ? it["end"] as Dictionary<string, object> : null;
                    DateTime d1, d2;
                    if (st != null && st.ContainsKey("dateTime") && DateTime.TryParse(Convert.ToString(st["dateTime"]), out d1))
                    {
                        fEv = d1.Date;
                        hIni = d1.ToString("HH:mm");
                    }
                    if (en != null && en.ContainsKey("dateTime") && DateTime.TryParse(Convert.ToString(en["dateTime"]), out d2))
                        hFin = d2.ToString("HH:mm");

                    using (var ins = new SqlCommand(@"
                        INSERT INTO dbo.Legal_CalendarioEventos (Titulo, TipoActuacion, CodigoPais, ZonaHoraria, FechaEvento, HoraInicio, HoraFin, HoraInicioTexto, HoraFinTexto, ConfirmadoPorAbogada, IdResponsableTitular, IdResponsableSuplente, Modalidad, EstadoEvento, OutlookEventId)
                        VALUES (@Tit, 'REUNION', 'EC', 'America/Guayaquil', @Fec, @Hi, @Hf, @HiT, @HfT, 1, @T, @S, 'VIRTUAL', 'PENDIENTE', @Oid)", con))
                    {
                        ins.Parameters.AddWithValue("@Tit", tit.Length > 180 ? tit.Substring(0, 180) : tit);
                        ins.Parameters.AddWithValue("@Fec", fEv);
                        ins.Parameters.AddWithValue("@Hi", int.Parse(hIni.Substring(0, 2)));
                        ins.Parameters.AddWithValue("@Hf", int.Parse(hFin.Substring(0, 2)));
                        ins.Parameters.AddWithValue("@HiT", hIni);
                        ins.Parameters.AddWithValue("@HfT", hFin);
                        ins.Parameters.AddWithValue("@T", defTit);
                        ins.Parameters.AddWithValue("@S", defSup);
                        ins.Parameters.AddWithValue("@Oid", oid);
                        ins.ExecuteNonQuery();
                    }
                    imp++;
                }
            }
        }
        return imp;
    }
}
