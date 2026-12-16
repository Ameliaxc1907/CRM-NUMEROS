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
    }
}
