using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Script.Serialization;

namespace AspxMvc.Legal.Datos
{
    /// <summary>
    /// Servicio de sincronización unidireccional (Números - Asesoría Legal y Tributaria -> Notion).
    /// Inspecciona dinámicamente el esquema de la base de datos en Notion y
    /// sincroniza Asuntos, Tareas y Reuniones/Eventos en segundo plano.
    /// </summary>
    public static class NotionSyncService
    {
        private static readonly HttpClient Http = CrearHttpClient();
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        private static HttpClient CrearHttpClient()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
            client.DefaultRequestHeaders.Add("Notion-Version", "2022-06-28");
            return client;
        }

        public static void MarcarEliminadaEnNotion(SqlConnection con, string notionPageId)
        {
            string pid = (notionPageId ?? "").Trim();
            if (string.IsNullOrEmpty(pid)) return;
            try
            {
                using (var cmd = new SqlCommand(@"
                    IF OBJECT_ID('dbo.LegalNotionExcluidos','U') IS NULL
                        CREATE TABLE dbo.LegalNotionExcluidos (NotionPageId NVARCHAR(80) PRIMARY KEY, FechaEliminacion DATETIME NOT NULL DEFAULT GETDATE());
                    IF NOT EXISTS (SELECT 1 FROM dbo.LegalNotionExcluidos WHERE NotionPageId = @P)
                        INSERT INTO dbo.LegalNotionExcluidos (NotionPageId) VALUES (@P);", con))
                {
                    cmd.Parameters.AddWithValue("@P", pid);
                    cmd.ExecuteNonQuery();
                }
            }
            catch { }

            string token = ResolverTokenUsuarioActual(con);
            if (string.IsNullOrEmpty(token)) return;
            Task.Run(async () =>
            {
                try
                {
                    using (var req = new HttpRequestMessage(new HttpMethod("PATCH"), "https://api.notion.com/v1/pages/" + Uri.EscapeDataString(pid)))
                    {
                        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                        req.Content = new StringContent("{\"archived\":true}", Encoding.UTF8, "application/json");
                        await Http.SendAsync(req).ConfigureAwait(false);
                    }
                }
                catch { }
            });
        }

        public static void SincronizarAsuntoAsync(int expedienteId, string codigo, string titulo, string estado, string responsable, DateTime? fechaLimite)
        {
            string titleText = string.IsNullOrWhiteSpace(codigo)
                ? "[Asunto] " + (titulo ?? "")
                : "[Asunto · " + codigo + "] " + (titulo ?? "");
            SincronizarEnSegundoPlano("dbo.LegalExpedientes", "ExpedienteId", expedienteId,
                titleText, fechaLimite.HasValue ? fechaLimite.Value.ToString("yyyy-MM-dd") : DateTime.Today.ToString("yyyy-MM-dd"),
                responsable, estado, null);
        }

        public static void SincronizarTareaAsync(int tareaId, string codigoExpediente, string titulo, string estado, string responsable, DateTime? fechaVencimiento)
        {
            string titleText = string.IsNullOrWhiteSpace(codigoExpediente)
                ? "[Tarea] " + (titulo ?? "")
                : "[Tarea · " + codigoExpediente + "] " + (titulo ?? "");
            SincronizarEnSegundoPlano("dbo.LegalTareas", "TareaId", tareaId,
                titleText, fechaVencimiento.HasValue ? fechaVencimiento.Value.ToString("yyyy-MM-dd") : DateTime.Today.ToString("yyyy-MM-dd"),
                responsable, estado, null);
        }

        public static void SincronizarEventoAsync(int idEvento, string tipoActuacion, string codigoExpediente, string titulo, string estado, string responsable, DateTime fechaEvento, string horaIniTxt, string enlace)
        {
            string tipoLbl = string.Equals(tipoActuacion, "REUNION", StringComparison.OrdinalIgnoreCase) ? "Reunión" : "Actuación";
            string titleText = string.IsNullOrWhiteSpace(codigoExpediente)
                ? "[" + tipoLbl + "] " + (titulo ?? "")
                : "[" + tipoLbl + " · " + codigoExpediente + "] " + (titulo ?? "");
            string fechaIso = fechaEvento.ToString("yyyy-MM-dd") + (string.IsNullOrWhiteSpace(horaIniTxt) ? "" : "T" + horaIniTxt.Trim() + ":00-05:00");
            SincronizarEnSegundoPlano("dbo.Legal_CalendarioEventos", "IdEvento", idEvento,
                titleText, fechaIso, responsable, estado, enlace);
        }

        public static void AsegurarTablaConexionesUsuario(SqlConnection con)
        {
            if (con == null) return;
            using (var cmd = new SqlCommand(@"
                IF OBJECT_ID('dbo.Legal_NotionConexionesUsuario', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.Legal_NotionConexionesUsuario (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        Usuario NVARCHAR(120) NOT NULL UNIQUE,
                        AccessToken NVARCHAR(500) NOT NULL,
                        WorkspaceId NVARCHAR(100) NULL,
                        WorkspaceName NVARCHAR(200) NULL,
                        BotId NVARCHAR(100) NULL,
                        OwnerEmail NVARCHAR(200) NULL,
                        OwnerName NVARCHAR(200) NULL,
                        DatabaseIdTareas NVARCHAR(100) NULL,
                        DatabaseNameTareas NVARCHAR(200) NULL,
                        DatabaseIdReuniones NVARCHAR(100) NULL,
                        DatabaseNameReuniones NVARCHAR(200) NULL,
                        FechaVinculacion DATETIME NOT NULL DEFAULT GETDATE(),
                        FechaActualizacion DATETIME NOT NULL DEFAULT GETDATE()
                    );
                END", con))
            {
                cmd.ExecuteNonQuery();
            }
        }

        private static string ObtenerUsuarioSesionActual()
        {
            try
            {
                var ctx = HttpContext.Current;
                if (ctx != null && ctx.Session != null)
                {
                    string u = Convert.ToString(ctx.Session["userName"] ?? ctx.Session["usuario"] ?? ctx.Session["userId"] ?? "").Trim();
                    if (!string.IsNullOrEmpty(u)) return u;
                }
            }
            catch { }
            return "";
        }

        private static string ResolverTokenUsuarioActual(SqlConnection con)
        {
            string tok, db;
            ResolverCredencialesNotion(con, ObtenerUsuarioSesionActual(), false, out tok, out db);
            return tok;
        }

        private static void ResolverCredencialesNotion(SqlConnection conExterno, string usuario, bool esEvento, out string token, out string dbId)
        {
            token = "";
            dbId = "";
            if (!string.IsNullOrEmpty(usuario))
            {
                try
                {
                    bool cerrar = conExterno == null;
                    var con = conExterno ?? LegalConexion.ObtenerConexion();
                    try
                    {
                        if (cerrar) con.Open();
                        using (var cmd = new SqlCommand(@"
                            IF OBJECT_ID('dbo.Legal_NotionConexionesUsuario', 'U') IS NOT NULL
                                SELECT TOP 1 AccessToken, ISNULL(DatabaseIdTareas,''), ISNULL(DatabaseIdReuniones,'')
                                FROM dbo.Legal_NotionConexionesUsuario
                                WHERE Usuario = @U;", con))
                        {
                            cmd.Parameters.AddWithValue("@U", usuario);
                            using (var rd = cmd.ExecuteReader())
                            {
                                if (rd.Read())
                                {
                                    string uTok = (rd.GetString(0) ?? "").Trim();
                                    string uTar = (rd.GetString(1) ?? "").Trim();
                                    string uReu = (rd.GetString(2) ?? "").Trim();
                                    if (!string.IsNullOrEmpty(uTok))
                                    {
                                        token = uTok;
                                        dbId = esEvento && !string.IsNullOrEmpty(uReu) ? uReu : uTar;
                                        if (!string.IsNullOrEmpty(dbId)) return;
                                    }
                                }
                            }
                        }
                    }
                    finally
                    {
                        if (cerrar) con.Dispose();
                    }
                }
                catch { }
            }

            token = (ConfigurationManager.AppSettings["Notion:ApiToken"] ?? "").Trim();
            dbId = esEvento
                ? (ConfigurationManager.AppSettings["Notion:ReunionesDatabaseId"] ?? "").Trim()
                : "";
            if (string.IsNullOrEmpty(dbId))
                dbId = (ConfigurationManager.AppSettings["Notion:DatabaseId"] ?? "").Trim();
        }

        private static void SincronizarEnSegundoPlano(string tabla, string pkCol, int idRegistro,
            string titulo, string fechaIso, string responsable, string estado, string enlace)
        {
            if (idRegistro <= 0) return;
            string token, dbId;
            ResolverCredencialesNotion(null, ObtenerUsuarioSesionActual(), tabla == "dbo.Legal_CalendarioEventos", out token, out dbId);
            if (string.IsNullOrEmpty(token) || string.IsNullOrEmpty(dbId)) return;

            Task.Run(async () =>
            {
                try
                {
                    string notionPageId = ObtenerNotionPageId(tabla, pkCol, idRegistro);
                    var schema = await ObtenerEsquemaDatabaseAsync(token, dbId).ConfigureAwait(false);
                    if (schema == null || schema.Tipos.Count == 0) return;

                    var propsPayload = ConstruirPropiedadesDinamicas(schema, titulo, fechaIso, responsable, estado, enlace);
                    if (propsPayload.Count == 0) return;

                    string nuevoPageId = null;
                    if (!string.IsNullOrWhiteSpace(notionPageId))
                    {
                        bool okPatch = await PatchPaginaAsync(token, notionPageId, propsPayload).ConfigureAwait(false);
                        if (!okPatch)
                            nuevoPageId = await CrearPaginaAsync(token, dbId, propsPayload).ConfigureAwait(false);
                    }
                    else
                    {
                        nuevoPageId = await CrearPaginaAsync(token, dbId, propsPayload).ConfigureAwait(false);
                    }

                    if (!string.IsNullOrWhiteSpace(nuevoPageId))
                        GuardarNotionPageId(tabla, pkCol, idRegistro, nuevoPageId);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("NotionSyncService (" + tabla + "#" + idRegistro + "): " + ex.Message);
                }
            });
        }

        private sealed class DbSchema
        {
            public Dictionary<string, string> Tipos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            public List<string> StatusOptions = new List<string>();
        }

        private static async Task<DbSchema> ObtenerEsquemaDatabaseAsync(string token, string dbId)
        {
            using (var req = new HttpRequestMessage(HttpMethod.Get, "https://api.notion.com/v1/databases/" + dbId))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                using (var resp = await Http.SendAsync(req).ConfigureAwait(false))
                {
                    if (!resp.IsSuccessStatusCode) return null;
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var obj = Json.Deserialize<Dictionary<string, object>>(body);
                    if (obj == null || !obj.ContainsKey("properties")) return null;
                    var props = obj["properties"] as Dictionary<string, object>;
                    if (props == null) return null;

                    var schema = new DbSchema();
                    foreach (var kv in props)
                    {
                        var meta = kv.Value as Dictionary<string, object>;
                        if (meta == null || !meta.ContainsKey("type")) continue;
                        string tipo = Convert.ToString(meta["type"]);
                        schema.Tipos[kv.Key] = tipo;

                        if (string.Equals(tipo, "status", StringComparison.OrdinalIgnoreCase) && schema.StatusOptions.Count == 0 && meta.ContainsKey("status"))
                        {
                            var stObj = meta["status"] as Dictionary<string, object>;
                            var opts = (stObj != null && stObj.ContainsKey("options")) ? stObj["options"] as System.Collections.ArrayList : null;
                            if (opts != null)
                            {
                                foreach (var o in opts)
                                {
                                    var om = o as Dictionary<string, object>;
                                    if (om != null && om.ContainsKey("name"))
                                    {
                                        string n = Convert.ToString(om["name"]);
                                        if (!string.IsNullOrWhiteSpace(n)) schema.StatusOptions.Add(n);
                                    }
                                }
                            }
                        }
                    }
                    return schema;
                }
            }
        }

        private static string ResolverStatusNotion(string estado, List<string> opciones)
        {
            string raw = (estado ?? "").Trim();
            if (opciones == null || opciones.Count == 0) return raw;

            foreach (string op in opciones)
                if (string.Equals(op, raw, StringComparison.OrdinalIgnoreCase)) return op;

            string up = raw.ToUpperInvariant();
            string[] candidatos;
            if (up.Contains("COMPLET") || up.Contains("CUMPLID") || up.Contains("FINALIZ") || up.Contains("REALIZ") || up.Contains("CERRAD") || up.Contains("ARCHIV") || up == "DONE")
                candidatos = new[] { "Done", "Completado", "Completada", "Listo", "Finalizado" };
            else if (up.Contains("PROGRES") || up.Contains("PROCES") || up.Contains("ACTIV") || up.Contains("URGENT") || up.Contains("CONFIRM") || up.Contains("ENVIAD"))
                candidatos = new[] { "En curso", "In progress", "En progreso", "En proceso" };
            else
                candidatos = new[] { "Sin empezar", "Not started", "Por hacer", "Pendiente" };

            foreach (string cand in candidatos)
                foreach (string op in opciones)
                    if (string.Equals(op, cand, StringComparison.OrdinalIgnoreCase)) return op;

            return opciones[0];
        }

        private static Dictionary<string, object> ConstruirPropiedadesDinamicas(
            DbSchema schema, string titulo, string fechaIso, string responsable, string estado, string enlace)
        {
            var props = new Dictionary<string, object>();
            string titleProp = null, dateProp = null, statusProp = null, statusType = null, respProp = null, urlProp = null;

            foreach (var kv in schema.Tipos)
            {
                string nombre = kv.Key;
                string tipo = (kv.Value ?? "").ToLowerInvariant();
                string low = nombre.ToLowerInvariant();

                if (tipo == "title" && titleProp == null) titleProp = nombre;
                else if (tipo == "date" && dateProp == null) dateProp = nombre;
                else if ((tipo == "status" || tipo == "select") && statusProp == null)
                {
                    statusProp = nombre;
                    statusType = tipo;
                }
                else if (tipo == "url" && urlProp == null) urlProp = nombre;
                else if (tipo == "rich_text")
                {
                    if (respProp == null || low.Contains("responsab") || low.Contains("abogad") || low.Contains("asignad"))
                        respProp = nombre;
                }
            }

            if (titleProp != null)
            {
                props[titleProp] = new Dictionary<string, object>
                {
                    ["title"] = new[] { new Dictionary<string, object> { ["text"] = new Dictionary<string, object> { ["content"] = titulo ?? "Sin título" } } }
                };
            }
            if (dateProp != null && !string.IsNullOrWhiteSpace(fechaIso))
            {
                props[dateProp] = new Dictionary<string, object>
                {
                    ["date"] = new Dictionary<string, object> { ["start"] = fechaIso }
                };
            }
            if (statusProp != null && !string.IsNullOrWhiteSpace(estado))
            {
                string valorEstado = (statusType == "status")
                    ? ResolverStatusNotion(estado, schema.StatusOptions)
                    : estado.Trim();
                if (!string.IsNullOrWhiteSpace(valorEstado))
                {
                    props[statusProp] = new Dictionary<string, object>
                    {
                        [statusType] = new Dictionary<string, object> { ["name"] = valorEstado }
                    };
                }
            }
            if (respProp != null && !string.IsNullOrWhiteSpace(responsable))
            {
                props[respProp] = new Dictionary<string, object>
                {
                    ["rich_text"] = new[] { new Dictionary<string, object> { ["text"] = new Dictionary<string, object> { ["content"] = responsable.Trim() } } }
                };
            }
            if (urlProp != null && !string.IsNullOrWhiteSpace(enlace) && enlace.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            {
                props[urlProp] = new Dictionary<string, object> { ["url"] = enlace.Trim() };
            }

            return props;
        }

        private static async Task<string> CrearPaginaAsync(string token, string dbId, Dictionary<string, object> props)
        {
            var payload = new Dictionary<string, object>
            {
                ["parent"] = new Dictionary<string, object> { ["database_id"] = dbId },
                ["properties"] = props
            };
            using (var req = new HttpRequestMessage(HttpMethod.Post, "https://api.notion.com/v1/pages"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                req.Content = new StringContent(Json.Serialize(payload), Encoding.UTF8, "application/json");
                using (var resp = await Http.SendAsync(req).ConfigureAwait(false))
                {
                    if (!resp.IsSuccessStatusCode) return null;
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var obj = Json.Deserialize<Dictionary<string, object>>(body);
                    return (obj != null && obj.ContainsKey("id")) ? Convert.ToString(obj["id"]) : null;
                }
            }
        }

        private static async Task<bool> PatchPaginaAsync(string token, string pageId, Dictionary<string, object> props)
        {
            var payload = new Dictionary<string, object> { ["properties"] = props };
            using (var req = new HttpRequestMessage(new HttpMethod("PATCH"), "https://api.notion.com/v1/pages/" + pageId))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                req.Content = new StringContent(Json.Serialize(payload), Encoding.UTF8, "application/json");
                using (var resp = await Http.SendAsync(req).ConfigureAwait(false))
                    return resp.IsSuccessStatusCode;
            }
        }

        private static string ObtenerNotionPageId(string tabla, string pkCol, int id)
        {
            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                using (var cmd = new SqlCommand("SELECT NotionPageId FROM " + tabla + " WHERE " + pkCol + " = @Id", con))
                {
                    cmd.Parameters.AddWithValue("@Id", id);
                    object val = cmd.ExecuteScalar();
                    return (val == null || val == DBNull.Value) ? null : Convert.ToString(val).Trim();
                }
            }
        }

        private static void GuardarNotionPageId(string tabla, string pkCol, int id, string pageId)
        {
            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                using (var cmd = new SqlCommand("UPDATE " + tabla + " SET NotionPageId = @Pid WHERE " + pkCol + " = @Id", con))
                {
                    cmd.Parameters.AddWithValue("@Pid", pageId);
                    cmd.Parameters.AddWithValue("@Id", id);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        private static readonly object _syncLock = new object();
        private static DateTime _ultimaImportacionUtc = DateTime.MinValue;
        private static bool _importandoAhora = false;

        /// <summary>
        /// Importa tareas y reuniones creadas/modificadas en Notion (incluyendo las generadas por Claude)
        /// hacia Números - Asesoría Legal y Tributaria, evitando duplicados mediante NotionPageId.
        /// </summary>
        public static void ImportarDesdeNotionSiCorresponde(int cooldownSegundos = 15, int esperaMaxMs = 4000)
        {
            string token = (ConfigurationManager.AppSettings["Notion:ApiToken"] ?? "").Trim();
            string dbTareas = (ConfigurationManager.AppSettings["Notion:DatabaseId"] ?? "").Trim();
            string dbReuniones = (ConfigurationManager.AppSettings["Notion:ReunionesDatabaseId"] ?? "").Trim();
            if (string.IsNullOrEmpty(token) || (string.IsNullOrEmpty(dbTareas) && string.IsNullOrEmpty(dbReuniones))) return;

            lock (_syncLock)
            {
                if (_importandoAhora) return;
                if ((DateTime.UtcNow - _ultimaImportacionUtc).TotalSeconds < cooldownSegundos) return;
                _importandoAhora = true;
            }

            Task t = Task.Run(async () =>
            {
                try
                {
                    if (!string.IsNullOrEmpty(dbTareas))
                        await ImportarTareasDesdeNotionAsync(token, dbTareas).ConfigureAwait(false);
                    if (!string.IsNullOrEmpty(dbReuniones))
                        await ImportarReunionesDesdeNotionAsync(token, dbReuniones).ConfigureAwait(false);
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine("NotionSyncService Import: " + ex.Message);
                }
                finally
                {
                    lock (_syncLock)
                    {
                        _ultimaImportacionUtc = DateTime.UtcNow;
                        _importandoAhora = false;
                    }
                }
            });

            try { if (esperaMaxMs > 0) t.Wait(esperaMaxMs); } catch { }
        }

        private static async Task<ArrayList> ConsultarDatabaseNotionAsync(string token, string dbId)
        {
            var payload = new Dictionary<string, object>
            {
                ["page_size"] = 50,
                ["sorts"] = new[] { new Dictionary<string, object> { ["timestamp"] = "last_edited_time", ["direction"] = "descending" } }
            };
            using (var req = new HttpRequestMessage(HttpMethod.Post, "https://api.notion.com/v1/databases/" + dbId + "/query"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                req.Content = new StringContent(Json.Serialize(payload), Encoding.UTF8, "application/json");
                using (var resp = await Http.SendAsync(req).ConfigureAwait(false))
                {
                    if (!resp.IsSuccessStatusCode) return null;
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    var obj = Json.Deserialize<Dictionary<string, object>>(body);
                    return (obj != null && obj.ContainsKey("results")) ? obj["results"] as ArrayList : null;
                }
            }
        }

        private static string ExtraerRichText(ArrayList arr)
        {
            if (arr == null || arr.Count == 0) return "";
            var sb = new StringBuilder();
            foreach (var item in arr)
            {
                var d = item as Dictionary<string, object>;
                if (d != null && d.ContainsKey("plain_text") && d["plain_text"] != null)
                    sb.Append(Convert.ToString(d["plain_text"]));
            }
            return sb.ToString().Trim();
        }

        private static void LeerPropiedadesPagina(Dictionary<string, object> props,
            out string titulo, out string estado, out string fechaStart, out string responsable, out string url)
        {
            titulo = ""; estado = ""; fechaStart = ""; responsable = ""; url = "";
            if (props == null) return;

            foreach (var kv in props)
            {
                var meta = kv.Value as Dictionary<string, object>;
                if (meta == null || !meta.ContainsKey("type")) continue;
                string tipo = (Convert.ToString(meta["type"]) ?? "").ToLowerInvariant();
                string low = kv.Key.ToLowerInvariant();

                if (tipo == "title" && string.IsNullOrEmpty(titulo))
                    titulo = ExtraerRichText(meta.ContainsKey("title") ? meta["title"] as ArrayList : null);
                else if ((tipo == "status" || tipo == "select") && string.IsNullOrEmpty(estado))
                {
                    var st = meta.ContainsKey(tipo) ? meta[tipo] as Dictionary<string, object> : null;
                    if (st != null && st.ContainsKey("name") && st["name"] != null)
                        estado = Convert.ToString(st["name"]).Trim();
                }
                else if (tipo == "date" && string.IsNullOrEmpty(fechaStart))
                {
                    var dt = meta.ContainsKey("date") ? meta["date"] as Dictionary<string, object> : null;
                    if (dt != null && dt.ContainsKey("start") && dt["start"] != null)
                        fechaStart = Convert.ToString(dt["start"]).Trim();
                }
                else if (tipo == "url" && string.IsNullOrEmpty(url) && meta.ContainsKey("url") && meta["url"] != null)
                    url = Convert.ToString(meta["url"]).Trim();
                else if (tipo == "rich_text")
                {
                    string txt = ExtraerRichText(meta.ContainsKey("rich_text") ? meta["rich_text"] as ArrayList : null);
                    if (!string.IsNullOrEmpty(txt) && (string.IsNullOrEmpty(responsable) || low.Contains("responsab") || low.Contains("asignad") || low.Contains("abogad")))
                        responsable = txt;
                }
            }
        }

        private static string ExtraerCodigoExpediente(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "";
            Match m = Regex.Match(texto, @"EXP-[A-Z0-9-]+", RegexOptions.IgnoreCase);
            return m.Success ? m.Value.ToUpperInvariant() : "";
        }

        private static string LimpiarPrefijoTitulo(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            return Regex.Replace(raw.Trim(), @"^\[[^\]]+\]\s*", "").Trim();
        }

        private static string MapearEstadoTareaDesdeNotion(string estadoNotion, out int avance)
        {
            string up = (estadoNotion ?? "").Trim().ToUpperInvariant();
            if (up.Contains("DONE") || up.Contains("LISTO") || up.Contains("COMPLET") || up.Contains("FINALIZ") || up.Contains("CERRAD"))
            {
                avance = 100;
                return "COMPLETADA";
            }
            if (up.Contains("CURSO") || up.Contains("PROGRESS") || up.Contains("PROGRES") || up.Contains("PROCES"))
            {
                avance = 50;
                return "EN_PROGRESO";
            }
            avance = 0;
            return "PENDIENTE";
        }

        private static DateTime? ParseFechaNotion(string fechaStart, out string horaTxt)
        {
            horaTxt = "";
            if (string.IsNullOrWhiteSpace(fechaStart)) return null;
            DateTimeOffset dto;
            if (DateTimeOffset.TryParse(fechaStart, CultureInfo.InvariantCulture, DateTimeStyles.None, out dto))
            {
                if (fechaStart.Contains("T")) horaTxt = dto.ToString("HH:mm");
                return dto.Date;
            }
            DateTime dt;
            if (DateTime.TryParse(fechaStart, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                return dt.Date;
            return null;
        }

        private static async Task ImportarTareasDesdeNotionAsync(string token, string dbId)
        {
            ArrayList results = await ConsultarDatabaseNotionAsync(token, dbId).ConfigureAwait(false);
            if (results == null || results.Count == 0) return;

            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                foreach (var item in results)
                {
                    var page = item as Dictionary<string, object>;
                    if (page == null) continue;
                    if (page.ContainsKey("archived") && Convert.ToBoolean(page["archived"])) continue;
                    if (page.ContainsKey("in_trash") && Convert.ToBoolean(page["in_trash"])) continue;

                    string pageId = page.ContainsKey("id") ? Convert.ToString(page["id"]).Trim() : "";
                    if (string.IsNullOrEmpty(pageId)) continue;

                    var props = page.ContainsKey("properties") ? page["properties"] as Dictionary<string, object> : null;
                    string rawTit, stNotion, fStart, resp, url;
                    LeerPropiedadesPagina(props, out rawTit, out stNotion, out fStart, out resp, out url);
                    if (string.IsNullOrWhiteSpace(rawTit)) continue;

                    // Si el pageId pertenece a Asuntos o Eventos, no duplicar como Tarea
                    using (var cmdOtro = new SqlCommand(
                        "SELECT TOP 1 1 FROM dbo.LegalExpedientes WHERE NotionPageId = @P " +
                        "UNION ALL SELECT TOP 1 1 FROM dbo.Legal_CalendarioEventos WHERE NotionPageId = @P", con))
                    {
                        cmdOtro.Parameters.AddWithValue("@P", pageId);
                        if (cmdOtro.ExecuteScalar() != null) continue;
                    }

                    string tituloLimpio = LimpiarPrefijoTitulo(rawTit);
                    if (string.IsNullOrWhiteSpace(tituloLimpio)) tituloLimpio = rawTit.Trim();
                    string codExp = ExtraerCodigoExpediente(rawTit);
                    int avance;
                    string estadoSys = MapearEstadoTareaDesdeNotion(stNotion, out avance);
                    string hTmp;
                    DateTime? fechaLim = ParseFechaNotion(fStart, out hTmp);

                    int? expId = null;
                    string respExp = "";
                    if (!string.IsNullOrEmpty(codExp))
                    {
                        using (var cmdExp = new SqlCommand(
                            "SELECT TOP 1 ExpedienteId, ISNULL(AbogadaResponsable,'') FROM dbo.LegalExpedientes WHERE UPPER(CodigoIdentificador) = @C", con))
                        {
                            cmdExp.Parameters.AddWithValue("@C", codExp);
                            using (var rExp = cmdExp.ExecuteReader())
                            {
                                if (rExp.Read())
                                {
                                    expId = rExp.GetInt32(0);
                                    respExp = rExp.GetString(1);
                                }
                            }
                        }
                    }

                    using (var cmdExcl = new SqlCommand(
                        "IF OBJECT_ID('dbo.LegalNotionExcluidos','U') IS NOT NULL SELECT COUNT(*) FROM dbo.LegalNotionExcluidos WHERE NotionPageId = @P ELSE SELECT 0", con))
                    {
                        cmdExcl.Parameters.AddWithValue("@P", pageId);
                        if (Convert.ToInt32(cmdExcl.ExecuteScalar()) > 0) continue;
                    }

                    int existeId = 0;
                    using (var cmdEx = new SqlCommand("SELECT TOP 1 TareaId FROM dbo.LegalTareas WHERE NotionPageId = @P", con))
                    {
                        cmdEx.Parameters.AddWithValue("@P", pageId);
                        object oId = cmdEx.ExecuteScalar();
                        if (oId != null && oId != DBNull.Value) existeId = Convert.ToInt32(oId);
                    }

                    if (existeId > 0)
                    {
                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.LegalTareas
                            SET Titulo = @Tit,
                                Estado = @Est,
                                PorcentajeAvance = CASE WHEN @Est = 'COMPLETADA' THEN 100 WHEN @Est = 'PENDIENTE' AND PorcentajeAvance = 100 THEN 0 ELSE PorcentajeAvance END,
                                FechaLimite = COALESCE(@Lim, FechaLimite),
                                Responsable = CASE WHEN @Resp <> '' THEN @Resp ELSE Responsable END,
                                ExpedienteId = COALESCE(@Exp, ExpedienteId)
                            WHERE TareaId = @Id", con))
                        {
                            cmdUpd.Parameters.AddWithValue("@Tit", tituloLimpio);
                            cmdUpd.Parameters.AddWithValue("@Est", estadoSys);
                            cmdUpd.Parameters.AddWithValue("@Lim", fechaLim.HasValue ? (object)fechaLim.Value : DBNull.Value);
                            cmdUpd.Parameters.AddWithValue("@Resp", (resp ?? "").Trim());
                            cmdUpd.Parameters.AddWithValue("@Exp", expId.HasValue ? (object)expId.Value : DBNull.Value);
                            cmdUpd.Parameters.AddWithValue("@Id", existeId);
                            cmdUpd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        string respFinal = !string.IsNullOrWhiteSpace(resp) ? resp.Trim() : (!string.IsNullOrWhiteSpace(respExp) ? respExp.Trim() : "Sin asignar");
                        using (var cmdIns = new SqlCommand(@"
                            INSERT INTO dbo.LegalTareas
                                (ExpedienteId, Titulo, Descripcion, Responsable, Prioridad, Estado, PorcentajeAvance, FechaLimite, UsuarioRegistro, NotionPageId)
                            VALUES
                                (@Exp, @Tit, @Desc, @Resp, 'NORMAL', @Est, @Av, @Lim, 'Notion/Claude', @Pid)", con))
                        {
                            cmdIns.Parameters.AddWithValue("@Exp", expId.HasValue ? (object)expId.Value : DBNull.Value);
                            cmdIns.Parameters.AddWithValue("@Tit", tituloLimpio);
                            cmdIns.Parameters.AddWithValue("@Desc", "Importada desde Notion");
                            cmdIns.Parameters.AddWithValue("@Resp", respFinal);
                            cmdIns.Parameters.AddWithValue("@Est", estadoSys);
                            cmdIns.Parameters.AddWithValue("@Av", avance);
                            cmdIns.Parameters.AddWithValue("@Lim", fechaLim.HasValue ? (object)fechaLim.Value : DBNull.Value);
                            cmdIns.Parameters.AddWithValue("@Pid", pageId);
                            cmdIns.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        private static async Task ImportarReunionesDesdeNotionAsync(string token, string dbId)
        {
            ArrayList results = await ConsultarDatabaseNotionAsync(token, dbId).ConfigureAwait(false);
            if (results == null || results.Count == 0) return;

            using (var con = LegalConexion.ObtenerConexion())
            {
                con.Open();
                int defTit = 1, defSup = 2;
                using (var cmdDef = new SqlCommand(
                    "SELECT TOP 1 IdResponsableTitular, IdResponsableSuplente FROM dbo.Legal_CalendarioEventos ORDER BY IdEvento DESC", con))
                {
                    using (var rDef = cmdDef.ExecuteReader())
                    {
                        if (rDef.Read())
                        {
                            defTit = rDef.GetInt32(0);
                            defSup = rDef.GetInt32(1);
                        }
                    }
                }

                foreach (var item in results)
                {
                    var page = item as Dictionary<string, object>;
                    if (page == null) continue;
                    if (page.ContainsKey("archived") && Convert.ToBoolean(page["archived"])) continue;
                    if (page.ContainsKey("in_trash") && Convert.ToBoolean(page["in_trash"])) continue;

                    string pageId = page.ContainsKey("id") ? Convert.ToString(page["id"]).Trim() : "";
                    if (string.IsNullOrEmpty(pageId)) continue;

                    var props = page.ContainsKey("properties") ? page["properties"] as Dictionary<string, object> : null;
                    string rawTit, stNotion, fStart, resp, url;
                    LeerPropiedadesPagina(props, out rawTit, out stNotion, out fStart, out resp, out url);
                    if (string.IsNullOrWhiteSpace(rawTit)) continue;
                    if (string.Equals(rawTit.Trim(), "Tu primera reunión", StringComparison.OrdinalIgnoreCase)) continue;

                    string tituloLimpio = LimpiarPrefijoTitulo(rawTit);
                    if (string.IsNullOrWhiteSpace(tituloLimpio)) tituloLimpio = rawTit.Trim();
                    string codExp = ExtraerCodigoExpediente(rawTit);
                    string horaIniTxt;
                    DateTime? fEv = ParseFechaNotion(fStart, out horaIniTxt);
                    if (!fEv.HasValue) continue;
                    if (string.IsNullOrEmpty(horaIniTxt)) horaIniTxt = "09:00";

                    int hIni = 9;
                    int.TryParse(horaIniTxt.Split(':')[0], out hIni);
                    int hFin = Math.Min(23, hIni + 1);
                    string horaFinTxt = hFin.ToString("00") + ":" + (horaIniTxt.Contains(":") ? horaIniTxt.Split(':')[1] : "00");
                    string mod = (!string.IsNullOrEmpty(url) && url.ToLowerInvariant().Contains("zoom")) ? "ZOOM"
                        : ((!string.IsNullOrEmpty(url) && url.ToLowerInvariant().Contains("teams")) ? "TEAMS" : "VIRTUAL");

                    using (var cmdExcl = new SqlCommand(
                        "IF OBJECT_ID('dbo.LegalNotionExcluidos','U') IS NOT NULL SELECT COUNT(*) FROM dbo.LegalNotionExcluidos WHERE NotionPageId = @P ELSE SELECT 0", con))
                    {
                        cmdExcl.Parameters.AddWithValue("@P", pageId);
                        if (Convert.ToInt32(cmdExcl.ExecuteScalar()) > 0) continue;
                    }

                    int existeId = 0;
                    using (var cmdEx = new SqlCommand("SELECT TOP 1 IdEvento FROM dbo.Legal_CalendarioEventos WHERE NotionPageId = @P", con))
                    {
                        cmdEx.Parameters.AddWithValue("@P", pageId);
                        object oId = cmdEx.ExecuteScalar();
                        if (oId != null && oId != DBNull.Value) existeId = Convert.ToInt32(oId);
                    }

                    if (existeId > 0)
                    {
                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.Legal_CalendarioEventos
                            SET Titulo = @Tit,
                                FechaEvento = @Fec,
                                HoraInicio = @HIni,
                                HoraFin = @HFin,
                                HoraInicioTexto = @HIniTxt,
                                HoraFinTexto = @HFinTxt,
                                EnlaceODireccion = CASE WHEN @Enl <> '' THEN @Enl ELSE EnlaceODireccion END
                            WHERE IdEvento = @Id", con))
                        {
                            cmdUpd.Parameters.AddWithValue("@Tit", tituloLimpio);
                            cmdUpd.Parameters.AddWithValue("@Fec", fEv.Value);
                            cmdUpd.Parameters.AddWithValue("@HIni", hIni);
                            cmdUpd.Parameters.AddWithValue("@HFin", hFin);
                            cmdUpd.Parameters.AddWithValue("@HIniTxt", horaIniTxt);
                            cmdUpd.Parameters.AddWithValue("@HFinTxt", horaFinTxt);
                            cmdUpd.Parameters.AddWithValue("@Enl", url ?? "");
                            cmdUpd.Parameters.AddWithValue("@Id", existeId);
                            cmdUpd.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        using (var cmdIns = new SqlCommand(@"
                            INSERT INTO dbo.Legal_CalendarioEventos
                                (CodigoExpediente, Titulo, TipoActuacion, CodigoPais, ZonaHoraria, FechaEvento,
                                 HoraInicio, HoraFin, HoraInicioTexto, HoraFinTexto, ConfirmadoPorAbogada,
                                 IdResponsableTitular, IdResponsableSuplente, Modalidad, EnlaceODireccion, EstadoEvento, NotionPageId)
                            VALUES
                                (@CodExp, @Tit, 'REUNION', 'EC', 'America/Guayaquil', @Fec,
                                 @HIni, @HFin, @HIniTxt, @HFinTxt, 0,
                                 @TitId, @SupId, @Mod, @Enl, 'PENDIENTE', @Pid)", con))
                        {
                            cmdIns.Parameters.AddWithValue("@CodExp", string.IsNullOrEmpty(codExp) ? (object)DBNull.Value : codExp);
                            cmdIns.Parameters.AddWithValue("@Tit", tituloLimpio);
                            cmdIns.Parameters.AddWithValue("@Fec", fEv.Value);
                            cmdIns.Parameters.AddWithValue("@HIni", hIni);
                            cmdIns.Parameters.AddWithValue("@HFin", hFin);
                            cmdIns.Parameters.AddWithValue("@HIniTxt", horaIniTxt);
                            cmdIns.Parameters.AddWithValue("@HFinTxt", horaFinTxt);
                            cmdIns.Parameters.AddWithValue("@TitId", defTit);
                            cmdIns.Parameters.AddWithValue("@SupId", defSup);
                            cmdIns.Parameters.AddWithValue("@Mod", mod);
                            cmdIns.Parameters.AddWithValue("@Enl", string.IsNullOrEmpty(url) ? (object)DBNull.Value : url);
                            cmdIns.Parameters.AddWithValue("@Pid", pageId);
                            cmdIns.ExecuteNonQuery();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Devuelve un resumen en vivo de las bases configuradas en Notion (columnas reales y últimos registros)
        /// para que Themis IA pueda verificar lo que existe en Notion y guiar al usuario.
        /// </summary>
        public static async Task<string> ObtenerResumenNotionParaIaAsync()
        {
            string token = (ConfigurationManager.AppSettings["Notion:ApiToken"] ?? "").Trim();
            string dbTareas = (ConfigurationManager.AppSettings["Notion:DatabaseId"] ?? "").Trim();
            string dbReuniones = (ConfigurationManager.AppSettings["Notion:ReunionesDatabaseId"] ?? "").Trim();
            if (string.IsNullOrEmpty(token)) return "(Notion no está configurado).";

            var sb = new StringBuilder();
            sb.AppendLine("=== ESTADO EN VIVO DE NOTION ===");
            try
            {
                if (!string.IsNullOrEmpty(dbTareas))
                    await AgregarResumenDbNotionAsync(token, dbTareas, "Base Tareas en Notion", sb).ConfigureAwait(false);
                if (!string.IsNullOrEmpty(dbReuniones))
                    await AgregarResumenDbNotionAsync(token, dbReuniones, "Base Reuniones en Notion", sb).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                sb.AppendLine("(No se pudo consultar Notion en este momento: " + ex.Message + ")");
            }
            return sb.ToString();
        }

        private static async Task AgregarResumenDbNotionAsync(string token, string dbId, string nombreDb, StringBuilder sb)
        {
            var schema = await ObtenerEsquemaDatabaseAsync(token, dbId).ConfigureAwait(false);
            if (schema == null) { sb.AppendLine(nombreDb + ": sin acceso o token inválido."); return; }

            var cols = new List<string>();
            foreach (var kv in schema.Tipos)
                cols.Add(kv.Key + " (" + kv.Value + ")");
            sb.AppendLine(nombreDb + " — Columnas: " + string.Join(", ", cols));
            if (schema.StatusOptions != null && schema.StatusOptions.Count > 0)
                sb.AppendLine("  Opciones válidas de Estado: " + string.Join(", ", schema.StatusOptions));

            sb.AppendLine("  Themis dispone de la estructura de esta base. Las fichas se consultan desde Notion.");
        }

        public static string ConsultarContextoNotionUsuario(SqlConnection con, string usuario)
        {
            if (con == null || string.IsNullOrWhiteSpace(usuario)) return "";
            string token = "", wsName = "", dbT = "", nomT = "", dbR = "", nomR = "";
            try
            {
                using (var cmd = new SqlCommand(@"
                    IF OBJECT_ID('dbo.Legal_NotionConexionesUsuario', 'U') IS NOT NULL
                        SELECT TOP 1 AccessToken, ISNULL(WorkspaceName,''), ISNULL(DatabaseIdTareas,''), ISNULL(DatabaseNameTareas,''),
                               ISNULL(DatabaseIdReuniones,''), ISNULL(DatabaseNameReuniones,'')
                        FROM dbo.Legal_NotionConexionesUsuario
                        WHERE Usuario = @U;", con))
                {
                    cmd.Parameters.AddWithValue("@U", usuario);
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            token = (rd.GetString(0) ?? "").Trim();
                            wsName = rd.GetString(1);
                            dbT = (rd.GetString(2) ?? "").Trim();
                            nomT = rd.GetString(3);
                            dbR = (rd.GetString(4) ?? "").Trim();
                            nomR = rd.GetString(5);
                        }
                    }
                }
            }
            catch { return ""; }

            if (string.IsNullOrEmpty(token))
                return "=== NOTION DEL USUARIO ===\nEl usuario no ha conectado aún su cuenta personal de Notion (puede vincularla en Configuración → Notion).";

            var sb = new StringBuilder();
            sb.AppendLine("=== NOTION DEL USUARIO" + (string.IsNullOrWhiteSpace(wsName) ? "" : " (" + wsName + ")") + " ===");
            if (!string.IsNullOrEmpty(dbT))
                ConsultarRegistrosDbNotion(token, dbT, string.IsNullOrWhiteSpace(nomT) ? "Tareas" : nomT, 25, sb);
            if (!string.IsNullOrEmpty(dbR) && !string.Equals(dbR, dbT, StringComparison.OrdinalIgnoreCase))
                ConsultarRegistrosDbNotion(token, dbR, string.IsNullOrWhiteSpace(nomR) ? "Reuniones" : nomR, 15, sb);
            if (string.IsNullOrEmpty(dbT) && string.IsNullOrEmpty(dbR))
                sb.AppendLine("Cuenta conectada, pero sin tablas de Tareas o Reuniones seleccionadas en Configuración → Notion.");
            return sb.ToString();
        }

        private static void ConsultarRegistrosDbNotion(string token, string dbId, string tituloTabla, int maxItems, StringBuilder sb)
        {
            try
            {
                string body = "{\"page_size\":" + maxItems + "}";
                using (var req = new HttpRequestMessage(HttpMethod.Post, "https://api.notion.com/v1/databases/" + Uri.EscapeDataString(dbId) + "/query"))
                {
                    req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                    req.Content = new StringContent(body, Encoding.UTF8, "application/json");
                    var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                    if (!resp.IsSuccessStatusCode)
                    {
                        sb.AppendLine("[" + tituloTabla + "]: No se pudo consultar en este momento (revisa los permisos en Configuración → Notion).");
                        return;
                    }
                    string raw = resp.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    var obj = Json.Deserialize<Dictionary<string, object>>(raw);
                    var results = (obj != null && obj.ContainsKey("results")) ? obj["results"] as ArrayList : null;
                    sb.AppendLine("[" + tituloTabla + " (" + (results != null ? results.Count : 0) + " registros recientes)]:");
                    if (results == null || results.Count == 0)
                    {
                        sb.AppendLine("- Sin registros.");
                        return;
                    }
                    foreach (object itemObj in results)
                    {
                        var page = itemObj as Dictionary<string, object>;
                        if (page == null) continue;
                        var props = page.ContainsKey("properties") ? page["properties"] as Dictionary<string, object> : null;
                        if (props == null) continue;
                        string tit = "", est = "", fec = "", respTxt = "";
                        foreach (var kv in props)
                        {
                            var meta = kv.Value as Dictionary<string, object>;
                            if (meta == null || !meta.ContainsKey("type")) continue;
                            string tp = Convert.ToString(meta["type"] ?? "");
                            if (tp == "title" && tit.Length == 0)
                                tit = ExtraerTextoArrayNotion(meta.ContainsKey("title") ? meta["title"] as ArrayList : null);
                            else if ((tp == "status" || tp == "select") && est.Length == 0)
                            {
                                var sub = meta.ContainsKey(tp) ? meta[tp] as Dictionary<string, object> : null;
                                if (sub != null && sub.ContainsKey("name")) est = Convert.ToString(sub["name"] ?? "");
                            }
                            else if (tp == "date" && fec.Length == 0)
                            {
                                var sub = meta.ContainsKey("date") ? meta["date"] as Dictionary<string, object> : null;
                                string s = (sub != null && sub.ContainsKey("start")) ? Convert.ToString(sub["start"] ?? "") : "";
                                DateTime dt;
                                if (s.Length >= 10 && DateTime.TryParseExact(s.Substring(0, 10), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                                    fec = dt.ToString("dd/MM/yyyy");
                            }
                            else if (tp == "people" && respTxt.Length == 0)
                            {
                                var arr = meta.ContainsKey("people") ? meta["people"] as ArrayList : null;
                                if (arr != null && arr.Count > 0)
                                {
                                    var nombres = new List<string>();
                                    foreach (object pObj in arr)
                                    {
                                        var p = pObj as Dictionary<string, object>;
                                        if (p != null && p.ContainsKey("name")) nombres.Add(Convert.ToString(p["name"] ?? ""));
                                    }
                                    respTxt = string.Join(", ", nombres);
                                }
                            }
                            else if (tp == "rich_text" && respTxt.Length == 0 && kv.Key.ToLowerInvariant().Contains("respons"))
                                respTxt = ExtraerTextoArrayNotion(meta.ContainsKey("rich_text") ? meta["rich_text"] as ArrayList : null);
                        }
                        if (tit.Length == 0) tit = "(Sin título)";
                        var linea = new StringBuilder("- " + tit);
                        if (est.Length > 0) linea.Append(" | Estado: " + est);
                        if (fec.Length > 0) linea.Append(" | Fecha: " + fec);
                        if (respTxt.Length > 0) linea.Append(" | Responsable: " + respTxt);
                        sb.AppendLine(linea.ToString());
                    }
                }
            }
            catch
            {
                sb.AppendLine("[" + tituloTabla + "]: No disponible temporalmente.");
            }
        }

        private static string ExtraerTextoArrayNotion(ArrayList arr)
        {
            if (arr == null) return "";
            var sb = new StringBuilder();
            foreach (object o in arr)
            {
                var d = o as Dictionary<string, object>;
                if (d != null && d.ContainsKey("plain_text") && d["plain_text"] != null)
                    sb.Append(Convert.ToString(d["plain_text"]));
            }
            return sb.ToString().Trim();
        }

        public static string ConsultarContextoCalendarioExternoUsuario(SqlConnection con, string usuario)
        {
            if (con == null || string.IsNullOrWhiteSpace(usuario)) return "";
            var cuentas = new List<Tuple<string, string, string, DateTime, string>>();
            try
            {
                using (var cmd = new SqlCommand(@"
                    IF OBJECT_ID('dbo.LegalCuentasOAuth', 'U') IS NOT NULL
                        SELECT Proveedor, ISNULL(AccessToken,''), ISNULL(RefreshToken,''), ISNULL(ExpiraUtc,'2000-01-01'), ISNULL(Correo,'')
                        FROM dbo.LegalCuentasOAuth
                        WHERE UsuarioLogin = @U AND ISNULL(Activo,0) = 1 AND ISNULL(AccessToken,'') <> '';", con))
                {
                    cmd.Parameters.AddWithValue("@U", usuario);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            string acc = DesprotegerTokenOAuth(r.GetString(1));
                            string refTok = DesprotegerTokenOAuth(r.GetString(2));
                            if (!string.IsNullOrEmpty(acc))
                                cuentas.Add(Tuple.Create((r.GetString(0) ?? "").ToUpperInvariant(), acc, refTok, r.GetDateTime(3), r.GetString(4)));
                        }
                    }
                }
            }
            catch { return ""; }

            if (cuentas.Count == 0) return "";
            var sb = new StringBuilder();
            DateTime desde = DateTime.UtcNow.AddDays(-1);
            DateTime hasta = DateTime.UtcNow.AddDays(30);

            foreach (var cta in cuentas)
            {
                if (cta.Item1 != "GOOGLE" && cta.Item1 != "MICROSOFT") continue;
                string token = RefrescarTokenOAuthSiExpira(con, usuario, cta.Item1, cta.Item2, cta.Item3, cta.Item4);
                if (string.IsNullOrEmpty(token)) continue;
                try
                {
                    if (cta.Item1 == "GOOGLE")
                    {
                        string url = "https://www.googleapis.com/calendar/v3/calendars/primary/events?singleEvents=true&orderBy=startTime&maxResults=20"
                            + "&timeMin=" + Uri.EscapeDataString(desde.ToString("yyyy-MM-ddTHH:mm:ssZ"))
                            + "&timeMax=" + Uri.EscapeDataString(hasta.ToString("yyyy-MM-ddTHH:mm:ssZ"));
                        using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                        {
                            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                            var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                            if (!resp.IsSuccessStatusCode) continue;
                            var obj = Json.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                            var items = (obj != null && obj.ContainsKey("items")) ? obj["items"] as ArrayList : null;
                            sb.AppendLine("=== GOOGLE CALENDAR DEL USUARIO (" + cta.Item5 + ") ===");
                            if (items == null || items.Count == 0) { sb.AppendLine("- Sin eventos próximos en 30 días."); continue; }
                            foreach (object itObj in items)
                            {
                                var ev = itObj as Dictionary<string, object>;
                                if (ev == null) continue;
                                string sum = ev.ContainsKey("summary") ? Convert.ToString(ev["summary"] ?? "") : "(Sin título)";
                                var st = ev.ContainsKey("start") ? ev["start"] as Dictionary<string, object> : null;
                                string f = FormatearFechaEventoExterno(st != null ? Convert.ToString((st.ContainsKey("dateTime") ? st["dateTime"] : (st.ContainsKey("date") ? st["date"] : "")) ?? "") : "");
                                sb.AppendLine("- " + (f.Length > 0 ? f + " | " : "") + sum);
                            }
                        }
                    }
                    else if (cta.Item1 == "MICROSOFT")
                    {
                        string url = "https://graph.microsoft.com/v1.0/me/calendarView?startDateTime="
                            + Uri.EscapeDataString(desde.ToString("yyyy-MM-ddTHH:mm:ssZ"))
                            + "&endDateTime=" + Uri.EscapeDataString(hasta.ToString("yyyy-MM-ddTHH:mm:ssZ"))
                            + "&$top=20&$orderby=start/dateTime";
                        using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                        {
                            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                            var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                            if (!resp.IsSuccessStatusCode) continue;
                            var obj = Json.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                            var items = (obj != null && obj.ContainsKey("value")) ? obj["value"] as ArrayList : null;
                            sb.AppendLine("=== OUTLOOK CALENDAR DEL USUARIO (" + cta.Item5 + ") ===");
                            if (items == null || items.Count == 0) { sb.AppendLine("- Sin eventos próximos en 30 días."); continue; }
                            foreach (object itObj in items)
                            {
                                var ev = itObj as Dictionary<string, object>;
                                if (ev == null) continue;
                                string sum = ev.ContainsKey("subject") ? Convert.ToString(ev["subject"] ?? "") : "(Sin título)";
                                var st = ev.ContainsKey("start") ? ev["start"] as Dictionary<string, object> : null;
                                string f = FormatearFechaEventoExterno(st != null && st.ContainsKey("dateTime") ? Convert.ToString(st["dateTime"] ?? "") : "");
                                sb.AppendLine("- " + (f.Length > 0 ? f + " | " : "") + sum);
                            }
                        }
                    }
                }
                catch { }
            }
            return sb.ToString();
        }

        private static string FormatearFechaEventoExterno(string iso)
        {
            if (string.IsNullOrWhiteSpace(iso)) return "";
            DateTime dt;
            if (DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out dt))
                return iso.Length > 10 ? dt.ToLocalTime().ToString("dd/MM/yyyy HH:mm") : dt.ToString("dd/MM/yyyy");
            return "";
        }

        private static string DesprotegerTokenOAuth(string val)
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

        private static string RefrescarTokenOAuthSiExpira(SqlConnection con, string usuario, string prov, string acc, string refTok, DateTime expUtc)
        {
            if (expUtc > DateTime.UtcNow.AddMinutes(2) || string.IsNullOrWhiteSpace(refTok)) return acc;
            try
            {
                string tokUrl, cid, csec;
                if (prov == "GOOGLE")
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
                if (string.IsNullOrEmpty(cid) || string.IsNullOrEmpty(csec)) return acc;
                var form = new FormUrlEncodedContent(new[]
                {
                    new KeyValuePair<string, string>("client_id", cid),
                    new KeyValuePair<string, string>("client_secret", csec),
                    new KeyValuePair<string, string>("refresh_token", refTok),
                    new KeyValuePair<string, string>("grant_type", "refresh_token")
                });
                var resp = Http.PostAsync(tokUrl, form).GetAwaiter().GetResult();
                if (!resp.IsSuccessStatusCode) return acc;
                var tok = Json.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                if (tok == null || !tok.ContainsKey("access_token")) return acc;
                string newAcc = Convert.ToString(tok["access_token"]);
                int exp = tok.ContainsKey("expires_in") ? Convert.ToInt32(tok["expires_in"]) : 3600;
                DateTime nuevaExp = DateTime.UtcNow.AddSeconds(Math.Max(60, exp));
                byte[] prot = System.Web.Security.MachineKey.Protect(Encoding.UTF8.GetBytes(newAcc), "Legal.Personal.OAuthToken");
                using (var cmd = new SqlCommand("UPDATE dbo.LegalCuentasOAuth SET AccessToken=@A, ExpiraUtc=@E WHERE UsuarioLogin=@U AND Proveedor=@P", con))
                {
                    cmd.Parameters.AddWithValue("@A", "ENC:" + HttpServerUtility.UrlTokenEncode(prot));
                    cmd.Parameters.AddWithValue("@E", nuevaExp);
                    cmd.Parameters.AddWithValue("@U", usuario);
                    cmd.Parameters.AddWithValue("@P", prov);
                    cmd.ExecuteNonQuery();
                }
                return newAcc;
            }
            catch { return acc; }
        }

        public static string ConsultarCorreosUsuario(SqlConnection con, string usuario)
        {
            if (con == null || string.IsNullOrWhiteSpace(usuario)) return "";
            var cuentas = new List<Tuple<string, string, string, DateTime, string>>();
            try
            {
                using (var cmd = new SqlCommand(@"
                    IF OBJECT_ID('dbo.LegalCuentasOAuth', 'U') IS NOT NULL
                        SELECT Proveedor, ISNULL(AccessToken,''), ISNULL(RefreshToken,''), ISNULL(ExpiraUtc,'2000-01-01'), ISNULL(Correo,'')
                        FROM dbo.LegalCuentasOAuth
                        WHERE UsuarioLogin = @U AND ISNULL(Activo,0) = 1 AND ISNULL(AccessToken,'') <> '';", con))
                {
                    cmd.Parameters.AddWithValue("@U", usuario);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            string acc = DesprotegerTokenOAuth(r.GetString(1));
                            string refTok = DesprotegerTokenOAuth(r.GetString(2));
                            if (!string.IsNullOrEmpty(acc))
                                cuentas.Add(Tuple.Create((r.GetString(0) ?? "").ToUpperInvariant(), acc, refTok, r.GetDateTime(3), r.GetString(4)));
                        }
                    }
                }
            }
            catch { return ""; }

            if (cuentas.Count == 0)
                return "=== CORREOS DEL USUARIO ===\nEl usuario no tiene correo vinculado (puede vincular Google o Microsoft en Configuración).";

            var sb = new StringBuilder();
            foreach (var cta in cuentas)
            {
                if (cta.Item1 != "GOOGLE" && cta.Item1 != "MICROSOFT") continue;
                string token = RefrescarTokenOAuthSiExpira(con, usuario, cta.Item1, cta.Item2, cta.Item3, cta.Item4);
                if (string.IsNullOrEmpty(token)) continue;
                try
                {
                    if (cta.Item1 == "GOOGLE")
                    {
                        using (var req = new HttpRequestMessage(HttpMethod.Get, "https://gmail.googleapis.com/gmail/v1/users/me/messages?maxResults=8&q=" + Uri.EscapeDataString("in:inbox")))
                        {
                            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                            var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                            if (!resp.IsSuccessStatusCode) continue;
                            var obj = Json.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                            var msgs = (obj != null && obj.ContainsKey("messages")) ? obj["messages"] as ArrayList : null;
                            sb.AppendLine("=== GMAIL DEL USUARIO (" + cta.Item5 + ") ===");
                            if (msgs == null || msgs.Count == 0) { sb.AppendLine("- Bandeja sin correos recientes."); continue; }
                            foreach (object mObj in msgs)
                            {
                                var m = mObj as Dictionary<string, object>;
                                string mid = (m != null && m.ContainsKey("id")) ? Convert.ToString(m["id"] ?? "") : "";
                                if (string.IsNullOrEmpty(mid)) continue;
                                using (var rDet = new HttpRequestMessage(HttpMethod.Get, "https://gmail.googleapis.com/gmail/v1/users/me/messages/" + Uri.EscapeDataString(mid) + "?format=metadata&metadataHeaders=From&metadataHeaders=Subject&metadataHeaders=Date"))
                                {
                                    rDet.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                                    var dResp = Http.SendAsync(rDet).GetAwaiter().GetResult();
                                    if (!dResp.IsSuccessStatusCode) continue;
                                    var dObj = Json.Deserialize<Dictionary<string, object>>(dResp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                                    string snippet = (dObj != null && dObj.ContainsKey("snippet")) ? Convert.ToString(dObj["snippet"] ?? "") : "";
                                    var pay = (dObj != null && dObj.ContainsKey("payload")) ? dObj["payload"] as Dictionary<string, object> : null;
                                    var hdrs = (pay != null && pay.ContainsKey("headers")) ? pay["headers"] as ArrayList : null;
                                    string from = "", subj = "";
                                    if (hdrs != null)
                                    {
                                        foreach (object hObj in hdrs)
                                        {
                                            var h = hObj as Dictionary<string, object>;
                                            if (h == null) continue;
                                            string hn = Convert.ToString(h["name"] ?? "");
                                            if (string.Equals(hn, "From", StringComparison.OrdinalIgnoreCase)) from = Convert.ToString(h["value"] ?? "");
                                            else if (string.Equals(hn, "Subject", StringComparison.OrdinalIgnoreCase)) subj = Convert.ToString(h["value"] ?? "");
                                        }
                                    }
                                    if (snippet.Length > 140) snippet = snippet.Substring(0, 140) + "...";
                                    sb.AppendLine("- De: " + from + " | Asunto: " + subj + (snippet.Length > 0 ? " | Resumen: " + snippet : ""));
                                }
                            }
                        }
                    }
                    else if (cta.Item1 == "MICROSOFT")
                    {
                        using (var req = new HttpRequestMessage(HttpMethod.Get, "https://graph.microsoft.com/v1.0/me/messages?$top=8&$select=subject,from,receivedDateTime,bodyPreview"))
                        {
                            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                            var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                            if (!resp.IsSuccessStatusCode) continue;
                            var obj = Json.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                            var vals = (obj != null && obj.ContainsKey("value")) ? obj["value"] as ArrayList : null;
                            sb.AppendLine("=== OUTLOOK DEL USUARIO (" + cta.Item5 + ") ===");
                            if (vals == null || vals.Count == 0) { sb.AppendLine("- Bandeja sin correos recientes."); continue; }
                            foreach (object vObj in vals)
                            {
                                var v = vObj as Dictionary<string, object>;
                                if (v == null) continue;
                                string subj = v.ContainsKey("subject") ? Convert.ToString(v["subject"] ?? "") : "";
                                string prev = v.ContainsKey("bodyPreview") ? Convert.ToString(v["bodyPreview"] ?? "") : "";
                                var fromD = v.ContainsKey("from") ? v["from"] as Dictionary<string, object> : null;
                                var ea = (fromD != null && fromD.ContainsKey("emailAddress")) ? fromD["emailAddress"] as Dictionary<string, object> : null;
                                string from = (ea != null && ea.ContainsKey("address")) ? Convert.ToString(ea["address"] ?? "") : "";
                                if (prev.Length > 140) prev = prev.Substring(0, 140) + "...";
                                sb.AppendLine("- De: " + from + " | Asunto: " + subj + (prev.Length > 0 ? " | Resumen: " + prev : ""));
                            }
                        }
                    }
                }
                catch { }
            }
            return sb.ToString();
        }

        public static bool EnviarCorreoOAuthUsuario(SqlConnection con, string usuario, string destinatario, string asunto, string cuerpo, out string detalleError)
        {
            detalleError = "";
            if (con == null || string.IsNullOrWhiteSpace(usuario)) { detalleError = "Usuario no autenticado."; return false; }
            if (string.IsNullOrWhiteSpace(destinatario) || !destinatario.Contains("@")) { detalleError = "Destinatario inválido."; return false; }

            var cuentas = new List<Tuple<string, string, string, DateTime, string>>();
            try
            {
                using (var cmd = new SqlCommand(@"
                    IF OBJECT_ID('dbo.LegalCuentasOAuth', 'U') IS NOT NULL
                        SELECT Proveedor, ISNULL(AccessToken,''), ISNULL(RefreshToken,''), ISNULL(ExpiraUtc,'2000-01-01'), ISNULL(Correo,'')
                        FROM dbo.LegalCuentasOAuth
                        WHERE UsuarioLogin = @U AND ISNULL(Activo,0) = 1 AND ISNULL(AccessToken,'') <> '';", con))
                {
                    cmd.Parameters.AddWithValue("@U", usuario);
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            string acc = DesprotegerTokenOAuth(r.GetString(1));
                            string refTok = DesprotegerTokenOAuth(r.GetString(2));
                            if (!string.IsNullOrEmpty(acc))
                                cuentas.Add(Tuple.Create((r.GetString(0) ?? "").ToUpperInvariant(), acc, refTok, r.GetDateTime(3), r.GetString(4)));
                        }
                    }
                }
            }
            catch { }

            foreach (var cta in cuentas)
            {
                if (cta.Item1 != "GOOGLE" && cta.Item1 != "MICROSOFT") continue;
                string token = RefrescarTokenOAuthSiExpira(con, usuario, cta.Item1, cta.Item2, cta.Item3, cta.Item4);
                if (string.IsNullOrEmpty(token)) continue;
                try
                {
                    if (cta.Item1 == "GOOGLE")
                    {
                        string subjB64 = "=?utf-8?B?" + Convert.ToBase64String(Encoding.UTF8.GetBytes(asunto ?? "")) + "?=";
                        string mime = "To: " + destinatario.Trim() + "\r\n" +
                                      "Subject: " + subjB64 + "\r\n" +
                                      "Content-Type: text/plain; charset=utf-8\r\n\r\n" +
                                      (cuerpo ?? "");
                        string raw = Convert.ToBase64String(Encoding.UTF8.GetBytes(mime)).Replace('+', '-').Replace('/', '_').TrimEnd('=');
                        string payload = Json.Serialize(new { raw = raw });
                        using (var req = new HttpRequestMessage(HttpMethod.Post, "https://gmail.googleapis.com/gmail/v1/users/me/messages/send"))
                        {
                            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                            req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
                            var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                            if (resp.IsSuccessStatusCode) return true;
                        }
                    }
                    else if (cta.Item1 == "MICROSOFT")
                    {
                        string payload = Json.Serialize(new
                        {
                            message = new
                            {
                                subject = asunto ?? "",
                                body = new { contentType = "Text", content = cuerpo ?? "" },
                                toRecipients = new[] { new { emailAddress = new { address = destinatario.Trim() } } }
                            }
                        });
                        using (var req = new HttpRequestMessage(HttpMethod.Post, "https://graph.microsoft.com/v1.0/me/sendMail"))
                        {
                            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                            req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
                            var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                            if (resp.IsSuccessStatusCode) return true;
                        }
                    }
                }
                catch { }
            }

            detalleError = "No tienes una cuenta de correo (Google o Microsoft) vinculada con permiso de envío. Configúrala en Configuración → Integraciones.";
            return false;
        }
    }
}
