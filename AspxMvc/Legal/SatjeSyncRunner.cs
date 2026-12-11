using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.SqlClient;
using AspxMvc.Legal.Datos;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web;
using System.Web.Script.Serialization;
using System.Xml;
using MimeKit;

namespace AspxMvc.Legal.Jobs
{
    public static class SatjeSyncRunner
    {
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };

        public static int Main(string[] args)
        {
            try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }

            string webConfigPath = ResolverWebConfig();
            string decHex, valHex, msTen, msCid, msSec, ggCid, ggSec, corpImapHost;
            int corpImapPort;
            LeerWebConfig(webConfigPath, out decHex, out valHex, out msTen, out msCid, out msSec, out ggCid, out ggSec, out corpImapHost, out corpImapPort);

            try
            {
                using (var con = LegalConexion.ObtenerConexion())
                {
                    con.Open();
                    AsegurarEsquema(con);
                    CargarTeamsFallback(con, ref msTen, ref msCid, ref msSec);

                    string prov = "", encAcc = "", encRef = "", correoCas = "", encCorp = "";
                    bool activo = false, syncAuto = true, enProgreso = false;
                    DateTime expUtc = DateTime.MinValue;
                    DateTime? syncInicio = null, ultSync = null;

                    using (var cmd = new SqlCommand(@"
                        SELECT TOP 1 ISNULL(Activo,0), ISNULL(SyncAutomatica,1), ISNULL(ProveedorOAuth,''),
                               ISNULL(AccessTokenCifrado,''), ISNULL(RefreshTokenCifrado,''), ISNULL(ExpiraUtc,'2000-01-01'),
                               ISNULL(SyncEnProgreso,0), SyncInicioUtc, UltimaSincronizacion,
                               ISNULL(CorreoCasillero,''), ISNULL(ClaveCifradaCorp,'')
                        FROM dbo.LegalConfigSatje WHERE ConfigId = 1", con))
                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read())
                        {
                            Console.WriteLine("SATJE_SKIP: Sin configuracion.");
                            return 0;
                        }
                        activo = Convert.ToBoolean(r[0]);
                        syncAuto = Convert.ToBoolean(r[1]);
                        prov = Convert.ToString(r[2]).Trim().ToUpperInvariant();
                        encAcc = Convert.ToString(r[3]).Trim();
                        encRef = Convert.ToString(r[4]).Trim();
                        expUtc = Convert.ToDateTime(r[5]);
                        enProgreso = Convert.ToBoolean(r[6]);
                        syncInicio = r[7] != DBNull.Value ? (DateTime?)Convert.ToDateTime(r[7]) : null;
                        ultSync = r[8] != DBNull.Value ? (DateTime?)Convert.ToDateTime(r[8]) : null;
                        correoCas = Convert.ToString(r[9]).Trim();
                        encCorp = Convert.ToString(r[10]).Trim();
                    }

                    bool tieneCorp = (prov == "CORPORATIVO_IMAP" && !string.IsNullOrEmpty(correoCas) && !string.IsNullOrEmpty(encCorp));
                    if (!activo || !syncAuto || string.IsNullOrEmpty(prov) || (string.IsNullOrEmpty(encAcc) && !tieneCorp))
                    {
                        Console.WriteLine("SATJE_SKIP: Buzon inactivo o no autorizado.");
                        return 0;
                    }

                    if (enProgreso && syncInicio.HasValue)
                    {
                        double mins = (DateTime.UtcNow - syncInicio.Value).TotalMinutes;
                        if (mins < 5)
                        {
                            Console.WriteLine("SATJE_SKIP: Sincronizacion previa aun en curso.");
                            return 0;
                        }
                        RegistrarAuditoria(con, "RECUPERAR_SYNC_SATJE", "LegalConfigSatje", 1, "Recuperando tras interrupcion previa (" + Math.Round(mins, 1) + " min).");
                    }

                    using (var cmdLock = new SqlCommand("UPDATE dbo.LegalConfigSatje SET SyncEnProgreso = 1, SyncInicioUtc = GETUTCDATE() WHERE ConfigId = 1", con))
                        cmdLock.ExecuteNonQuery();

                    try
                    {
                        int intentos = 0;
                        Exception ultimoEx = null;
                        int nuevos = 0;
                        int[] esperasMs = { 2000, 5000, 10000 };

                        for (int i = 0; i < 3; i++)
                        {
                            intentos = i + 1;
                            try
                            {
                                DateTime desdeUtc = ultSync.HasValue ? ultSync.Value.AddHours(-19) : DateTime.UtcNow.AddDays(-7);
                                if (prov == "CORPORATIVO_IMAP")
                                {
                                    string claveCorp = DesprotegerToken(encCorp, decHex, valHex);
                                    if (string.IsNullOrEmpty(claveCorp))
                                        throw new InvalidOperationException("Credencial corporativa SATJE no descifrable o requiere reconexion.");
                                    nuevos = LeerEInsertarNotificacionesCorp(con, correoCas, claveCorp, corpImapHost, corpImapPort, desdeUtc);
                                }
                                else
                                {
                                    string access = DesprotegerToken(encAcc, decHex, valHex);
                                    string refresh = DesprotegerToken(encRef, decHex, valHex);
                                    if (string.IsNullOrEmpty(access))
                                        throw new InvalidOperationException("Token SATJE no descifrable o requiere reautorizacion.");

                                    if (expUtc <= DateTime.UtcNow.AddMinutes(2) && !string.IsNullOrEmpty(refresh))
                                    {
                                        access = RefrescarTokenConReintento(con, prov, refresh, decHex, valHex, msTen, msCid, msSec, ggCid, ggSec, out expUtc);
                                        encAcc = ProtegerToken(access, decHex, valHex);
                                    }
                                    nuevos = LeerEInsertarNotificaciones(con, prov, access, desdeUtc);
                                }
                                ultimoEx = null;
                                break;
                            }
                            catch (Exception ex)
                            {
                                ultimoEx = ex;
                                if (i < 2) Thread.Sleep(esperasMs[i]);
                            }
                        }

                        if (ultimoEx != null)
                        {
                            string msgErr = ultimoEx.Message ?? "Error de sincronizacion";
                            if (msgErr.Length > 280) msgErr = msgErr.Substring(0, 280);
                            using (var cmdErr = new SqlCommand("UPDATE dbo.LegalConfigSatje SET UltimoError = @E, Reintentos = @R WHERE ConfigId = 1", con))
                            {
                                cmdErr.Parameters.AddWithValue("@E", msgErr);
                                cmdErr.Parameters.AddWithValue("@R", intentos);
                                cmdErr.ExecuteNonQuery();
                            }
                            RegistrarAuditoria(con, "SINCRONIZAR_SATJE_ERROR", "LegalConfigSatje", 1, "Tras " + intentos + " intentos: " + msgErr);
                            Console.Error.WriteLine("SATJE_ERROR: " + msgErr);
                            return 1;
                        }

                        using (var cmdOk = new SqlCommand("UPDATE dbo.LegalConfigSatje SET UltimaSincronizacion = DATEADD(hour, -5, GETUTCDATE()), UltimoError = NULL, Reintentos = 0 WHERE ConfigId = 1", con))
                            cmdOk.ExecuteNonQuery();

                        RegistrarAuditoria(con, "SINCRONIZAR_SATJE_AUTO", "LegalNotificacionesSatje", nuevos, "Sincronizacion automatica completada. Nuevas: " + nuevos);
                        Console.WriteLine("SATJE_OK: nuevas=" + nuevos);
                        return 0;
                    }
                    finally
                    {
                        using (var cmdUnlock = new SqlCommand("UPDATE dbo.LegalConfigSatje SET SyncEnProgreso = 0 WHERE ConfigId = 1", con))
                            cmdUnlock.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("SATJE_FATAL: " + ex.Message);
                return 2;
            }
        }

        private static string ResolverWebConfig()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string p1 = Path.Combine(baseDir, "Web.config");
            if (File.Exists(p1)) return p1;
            string p2 = Path.GetFullPath(Path.Combine(baseDir, "..", "Web.config"));
            if (File.Exists(p2)) return p2;
            return "";
        }

        private static void LeerWebConfig(string path, out string decHex, out string valHex, out string msTen, out string msCid, out string msSec, out string ggCid, out string ggSec, out string corpImapHost, out int corpImapPort)
        {
            decHex = ""; valHex = ""; msTen = ""; msCid = ""; msSec = ""; ggCid = ""; ggSec = "";
            corpImapHost = ""; corpImapPort = 993;
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return;
            var doc = new XmlDocument();
            doc.Load(path);
            var mk = doc.SelectSingleNode("//system.web/machineKey");
            if (mk != null && mk.Attributes != null)
            {
                if (mk.Attributes["decryptionKey"] != null) decHex = mk.Attributes["decryptionKey"].Value;
                if (mk.Attributes["validationKey"] != null) valHex = mk.Attributes["validationKey"].Value;
            }
            foreach (XmlNode n in doc.SelectNodes("//appSettings/add"))
            {
                if (n.Attributes == null || n.Attributes["key"] == null || n.Attributes["value"] == null) continue;
                string k = n.Attributes["key"].Value, v = (n.Attributes["value"].Value ?? "").Trim();
                if (k == "OAuth:MicrosoftTenantId") msTen = v;
                else if (k == "OAuth:MicrosoftClientId") msCid = v;
                else if (k == "OAuth:MicrosoftClientSecret") msSec = v;
                else if (k == "OAuth:GoogleClientId") ggCid = v;
                else if (k == "OAuth:GoogleClientSecret") ggSec = v;
                else if (k == "CorreoCorp:ImapHost") corpImapHost = v;
                else if (k == "CorreoCorp:ImapPort") { int p; if (int.TryParse(v, out p) && p > 0) corpImapPort = p; }
            }
        }

        private static void CargarTeamsFallback(SqlConnection con, ref string msTen, ref string msCid, ref string msSec)
        {
            if (!string.IsNullOrEmpty(msCid) && !string.IsNullOrEmpty(msSec)) return;
            try
            {
                using (var cmd = new SqlCommand("IF OBJECT_ID('dbo.LegalConfigVideo','U') IS NOT NULL SELECT TOP 1 ISNULL(TeamsTenantId,''), ISNULL(TeamsClientId,''), ISNULL(TeamsClientSecret,'') FROM dbo.LegalConfigVideo WHERE ConfigId = 1", con))
                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        if (string.IsNullOrEmpty(msTen)) msTen = Convert.ToString(r[0]).Trim();
                        if (string.IsNullOrEmpty(msCid)) msCid = Convert.ToString(r[1]).Trim();
                        if (string.IsNullOrEmpty(msSec)) msSec = Convert.ToString(r[2]).Trim();
                    }
                }
            }
            catch { }
        }

        private static void ObtenerClaves(string decHex, string valHex, out byte[] aesKey, out byte[] hmacKey)
        {
            using (var sha = SHA256.Create())
            {
                aesKey = sha.ComputeHash(Encoding.UTF8.GetBytes("Legal.SATJE.AES|" + decHex));
                hmacKey = sha.ComputeHash(Encoding.UTF8.GetBytes("Legal.SATJE.HMAC|" + valHex));
            }
        }

        private static string ProtegerToken(string plain, string decHex, string valHex)
        {
            if (string.IsNullOrEmpty(plain)) return "";
            byte[] aesKey, hmacKey;
            ObtenerClaves(decHex, valHex, out aesKey, out hmacKey);
            using (var aes = Aes.Create())
            {
                aes.Key = aesKey;
                aes.GenerateIV();
                byte[] plainBytes = Encoding.UTF8.GetBytes(plain);
                byte[] cipherBytes;
                using (var enc = aes.CreateEncryptor())
                    cipherBytes = enc.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
                byte[] combined = new byte[aes.IV.Length + cipherBytes.Length];
                Buffer.BlockCopy(aes.IV, 0, combined, 0, aes.IV.Length);
                Buffer.BlockCopy(cipherBytes, 0, combined, aes.IV.Length, cipherBytes.Length);
                byte[] tag;
                using (var hmac = new HMACSHA256(hmacKey))
                    tag = hmac.ComputeHash(combined);
                byte[] finalBuf = new byte[combined.Length + tag.Length];
                Buffer.BlockCopy(combined, 0, finalBuf, 0, combined.Length);
                Buffer.BlockCopy(tag, 0, finalBuf, combined.Length, tag.Length);
                return "AES:" + Convert.ToBase64String(finalBuf);
            }
        }

        private static string DesprotegerToken(string cipher, string decHex, string valHex)
        {
            if (string.IsNullOrEmpty(cipher) || !cipher.StartsWith("AES:", StringComparison.Ordinal)) return "";
            try
            {
                byte[] buf = Convert.FromBase64String(cipher.Substring(4));
                if (buf.Length < 49) return "";
                byte[] aesKey, hmacKey;
                ObtenerClaves(decHex, valHex, out aesKey, out hmacKey);
                int dataLen = buf.Length - 32;
                byte[] combined = new byte[dataLen];
                Buffer.BlockCopy(buf, 0, combined, 0, dataLen);
                byte[] tag;
                using (var hmac = new HMACSHA256(hmacKey))
                    tag = hmac.ComputeHash(combined);
                int diff = 0;
                for (int i = 0; i < 32; i++) diff |= (tag[i] ^ buf[dataLen + i]);
                if (diff != 0) return "";
                using (var aes = Aes.Create())
                {
                    aes.Key = aesKey;
                    byte[] iv = new byte[16];
                    Buffer.BlockCopy(combined, 0, iv, 0, 16);
                    aes.IV = iv;
                    using (var dec = aes.CreateDecryptor())
                        return Encoding.UTF8.GetString(dec.TransformFinalBlock(combined, 16, combined.Length - 16));
                }
            }
            catch { return ""; }
        }

        private static void AsegurarEsquema(SqlConnection con)
        {
            using (var cmd = new SqlCommand(@"
                IF COL_LENGTH('dbo.LegalConfigSatje','SyncEnProgreso') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD SyncEnProgreso BIT NOT NULL DEFAULT 0;
                IF COL_LENGTH('dbo.LegalConfigSatje','SyncInicioUtc') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD SyncInicioUtc DATETIME NULL;
                IF COL_LENGTH('dbo.LegalConfigSatje','Reintentos') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD Reintentos INT NOT NULL DEFAULT 0;
                IF COL_LENGTH('dbo.LegalConfigSatje','ClaveCifradaCorp') IS NULL ALTER TABLE dbo.LegalConfigSatje ADD ClaveCifradaCorp NVARCHAR(MAX) NULL;", con))
                cmd.ExecuteNonQuery();
        }

        private static string RefrescarTokenConReintento(SqlConnection con, string prov, string refresh, string decHex, string valHex,
            string msTen, string msCid, string msSec, string ggCid, string ggSec, out DateTime nuevoExp)
        {
            var js = new JavaScriptSerializer();
            string tokUrl = prov == "GOOGLE"
                ? "https://oauth2.googleapis.com/token"
                : "https://login.microsoftonline.com/" + Uri.EscapeDataString(string.IsNullOrEmpty(msTen) ? "common" : msTen) + "/oauth2/v2.0/token";

            var resp = Http.PostAsync(tokUrl, new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("client_id", prov == "GOOGLE" ? ggCid : msCid),
                new KeyValuePair<string, string>("client_secret", prov == "GOOGLE" ? ggSec : msSec),
                new KeyValuePair<string, string>("refresh_token", refresh),
                new KeyValuePair<string, string>("grant_type", "refresh_token")
            })).GetAwaiter().GetResult();

            if (!resp.IsSuccessStatusCode)
                throw new InvalidOperationException("No se pudo renovar el token OAuth SATJE (" + (int)resp.StatusCode + ").");

            var tok = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
            string nuevo = tok.ContainsKey("access_token") ? Convert.ToString(tok["access_token"]) : "";
            int exp = tok.ContainsKey("expires_in") ? Convert.ToInt32(tok["expires_in"]) : 3600;
            nuevoExp = DateTime.UtcNow.AddSeconds(Math.Max(300, exp - 120));

            if (!string.IsNullOrEmpty(nuevo))
            {
                using (var cmd = new SqlCommand("UPDATE dbo.LegalConfigSatje SET AccessTokenCifrado = @A, ExpiraUtc = @E WHERE ConfigId = 1", con))
                {
                    cmd.Parameters.AddWithValue("@A", ProtegerToken(nuevo, decHex, valHex));
                    cmd.Parameters.AddWithValue("@E", nuevoExp);
                    cmd.ExecuteNonQuery();
                }
            }
            return nuevo;
        }

        private static int LeerEInsertarNotificacionesCorp(SqlConnection con, string correoCas, string claveCorp, string imapHost, int imapPort, DateTime desdeUtc)
        {
            string resImap, dummySmtp;
            int resPort, dummySmtpPort;
            LegalConexion.ResolverServidorCorreo(correoCas, imapHost, imapPort, imapHost, 465, out resImap, out resPort, out dummySmtp, out dummySmtpPort);
            imapHost = resImap;
            imapPort = resPort;
            if (string.IsNullOrEmpty(imapHost))
                throw new InvalidOperationException("No esta configurado CorreoCorp:ImapHost en Web.config.");

            var existentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmdEx = new SqlCommand("SELECT MensajeUid FROM dbo.LegalNotificacionesSatje", con))
            using (var rex = cmdEx.ExecuteReader())
                while (rex.Read()) existentes.Add(Convert.ToString(rex[0]));

            int nuevos = 0;
            using (var imap = new MailKit.Net.Imap.ImapClient())
            {
                imap.Timeout = 25000;
                imap.SslProtocols = System.Security.Authentication.SslProtocols.Tls12;
                var secOpt = (imapPort == 143) ? MailKit.Security.SecureSocketOptions.StartTls : MailKit.Security.SecureSocketOptions.SslOnConnect;
                imap.Connect(imapHost, imapPort > 0 ? imapPort : 993, secOpt);
                imap.Authenticate(correoCas, claveCorp);
                var inbox = imap.Inbox;
                inbox.Open(MailKit.FolderAccess.ReadOnly);
                var query = MailKit.Search.SearchQuery.DeliveredAfter(desdeUtc.Date).And(
                    MailKit.Search.SearchQuery.SubjectContains("satje")
                        .Or(MailKit.Search.SearchQuery.SubjectContains("funcion judicial"))
                        .Or(MailKit.Search.SearchQuery.SubjectContains("casillero"))
                        .Or(MailKit.Search.SearchQuery.SubjectContains("providencia"))
                        .Or(MailKit.Search.SearchQuery.SubjectContains("citacion"))
                        .Or(MailKit.Search.SearchQuery.BodyContains("satje"))
                        .Or(MailKit.Search.SearchQuery.BodyContains("funcionjudicial"))
                        .Or(MailKit.Search.SearchQuery.BodyContains("casillero judicial")));
                var uids = inbox.Search(query);
                int start = Math.Max(0, uids.Count - 25);
                for (int i = uids.Count - 1; i >= start; i--)
                {
                    var mime = inbox.GetMessage(uids[i]);
                    string msgId = !string.IsNullOrEmpty(mime.MessageId) ? mime.MessageId : uids[i].Id.ToString();
                    string uid = "IMAP-" + msgId;
                    if (existentes.Contains(uid)) continue;
                    string tit = mime.Subject ?? "Notificación SATJE";
                    string cue = !string.IsNullOrWhiteSpace(mime.TextBody) ? mime.TextBody : "";
                    if (cue.Length > 900) cue = cue.Substring(0, 900);
                    string de = mime.From != null ? mime.From.ToString() : "";
                    DateTime fec = mime.Date != DateTimeOffset.MinValue ? mime.Date.UtcDateTime.AddHours(-5) : DateTime.UtcNow.AddHours(-5);
                    if (InsertarNotif(con, uid, tit, cue, de, fec)) nuevos++;
                    existentes.Add(uid);
                }
                imap.Disconnect(true);
            }
            return nuevos;
        }

        private static int LeerEInsertarNotificaciones(SqlConnection con, string prov, string token, DateTime desdeUtc)
        {
            var js = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            var existentes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var cmdEx = new SqlCommand("SELECT MensajeUid FROM dbo.LegalNotificacionesSatje", con))
            using (var rex = cmdEx.ExecuteReader())
                while (rex.Read()) existentes.Add(Convert.ToString(rex[0]));

            int nuevos = 0;
            if (prov == "GOOGLE")
            {
                long unix = (long)(desdeUtc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
                string q = "(satje OR \"funcion judicial\" OR \"casillero judicial\" OR providencia OR citacion) after:" + Math.Max(0, unix);
                string listUrl = "https://gmail.googleapis.com/gmail/v1/users/me/messages?maxResults=25&q=" + Uri.EscapeDataString(q);
                using (var req = new HttpRequestMessage(HttpMethod.Get, listUrl))
                {
                    req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                    var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                    if (!resp.IsSuccessStatusCode) throw new InvalidOperationException("Error Gmail SATJE (" + (int)resp.StatusCode + ").");
                    var obj = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                    if (obj != null && obj.ContainsKey("messages") && obj["messages"] is ArrayList)
                    {
                        foreach (Dictionary<string, object> mRef in (ArrayList)obj["messages"])
                        {
                            string gid = Convert.ToString(mRef["id"]);
                            string uid = "GMAIL-" + gid;
                            if (existentes.Contains(uid)) continue;

                            using (var reqMsg = new HttpRequestMessage(HttpMethod.Get, "https://gmail.googleapis.com/gmail/v1/users/me/messages/" + Uri.EscapeDataString(gid) + "?format=raw"))
                            {
                                reqMsg.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                                var rMsg = Http.SendAsync(reqMsg).GetAwaiter().GetResult();
                                if (!rMsg.IsSuccessStatusCode) continue;
                                var msgObj = js.Deserialize<Dictionary<string, object>>(rMsg.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                                if (msgObj == null || !msgObj.ContainsKey("raw")) continue;
                                string raw = Convert.ToString(msgObj["raw"]).Replace('-', '+').Replace('_', '/');
                                while (raw.Length % 4 != 0) raw += "=";
                                using (var ms = new MemoryStream(Convert.FromBase64String(raw)))
                                {
                                    var mime = MimeMessage.Load(ms);
                                    string tit = string.IsNullOrWhiteSpace(mime.Subject) ? "Notificación SATJE" : mime.Subject.Trim();
                                    string cue = !string.IsNullOrWhiteSpace(mime.TextBody) ? mime.TextBody : (mime.HtmlBody ?? "");
                                    cue = Regex.Replace(cue, "<[^>]+>", " ").Trim();
                                    if (cue.Length > 900) cue = cue.Substring(0, 900);
                                    string de = mime.From != null ? mime.From.ToString() : "";
                                    DateTime fec = mime.Date != DateTimeOffset.MinValue ? mime.Date.UtcDateTime.AddHours(-5) : DateTime.UtcNow.AddHours(-5);
                                    if (InsertarNotif(con, uid, tit, cue, de, fec)) nuevos++;
                                    existentes.Add(uid);
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                string url = "https://graph.microsoft.com/v1.0/me/messages?$top=25&$search=" + Uri.EscapeDataString("\"satje OR funcion judicial OR casillero\"");
                using (var req = new HttpRequestMessage(HttpMethod.Get, url))
                {
                    req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
                    var resp = Http.SendAsync(req).GetAwaiter().GetResult();
                    if (!resp.IsSuccessStatusCode) throw new InvalidOperationException("Error Graph SATJE (" + (int)resp.StatusCode + ").");
                    var obj = js.Deserialize<Dictionary<string, object>>(resp.Content.ReadAsStringAsync().GetAwaiter().GetResult());
                    if (obj != null && obj.ContainsKey("value") && obj["value"] is ArrayList)
                    {
                        foreach (Dictionary<string, object> m in (ArrayList)obj["value"])
                        {
                            string uid = "M365-" + Convert.ToString(m["id"]);
                            if (existentes.Contains(uid)) continue;
                            string tit = Convert.ToString(m.ContainsKey("subject") ? m["subject"] : "Notificación SATJE");
                            string cue = Convert.ToString(m.ContainsKey("bodyPreview") ? m["bodyPreview"] : "");
                            if (cue.Length > 900) cue = cue.Substring(0, 900);
                            string de = "";
                            try
                            {
                                var frm = m["from"] as Dictionary<string, object>;
                                var ea = frm["emailAddress"] as Dictionary<string, object>;
                                de = Convert.ToString(ea["address"]);
                            }
                            catch { }
                            DateTime fec = DateTime.UtcNow.AddHours(-5);
                            if (m.ContainsKey("receivedDateTime") && m["receivedDateTime"] != null)
                            {
                                DateTime parsed;
                                if (DateTime.TryParse(Convert.ToString(m["receivedDateTime"]), out parsed)) fec = parsed.ToUniversalTime().AddHours(-5);
                            }
                            if (InsertarNotif(con, uid, tit, cue, de, fec)) nuevos++;
                            existentes.Add(uid);
                        }
                    }
                }
            }
            return nuevos;
        }

        private static bool InsertarNotif(SqlConnection con, string uid, string titulo, string resumen, string remitente, DateTime fecha)
        {
            string texto = titulo + " " + resumen;
            string numProceso = "";
            var mProc = Regex.Match(texto, @"\b\d{5}-\d{4}-\d{4,6}[A-Z]?\b");
            if (mProc.Success) numProceso = mProc.Value;

            int? expId = null;
            string enlace = "Asuntos.aspx";
            if (!string.IsNullOrEmpty(numProceso))
            {
                using (var cmdExp = new SqlCommand(@"
                    SELECT TOP 1 ExpedienteId, ISNULL(CodigoIdentificador,'')
                    FROM dbo.LegalExpedientes
                    WHERE ISNULL(NumeroProceso,'') = @P OR CodigoIdentificador LIKE '%' + @P + '%' OR Titulo LIKE '%' + @P + '%'", con))
                {
                    cmdExp.Parameters.AddWithValue("@P", numProceso);
                    using (var re = cmdExp.ExecuteReader())
                    {
                        if (re.Read())
                        {
                            expId = Convert.ToInt32(re[0]);
                            string cod = Convert.ToString(re[1]).Trim();
                            enlace = "FichaAsunto.aspx?id=" + HttpUtility.UrlEncode(string.IsNullOrEmpty(cod) ? ("EXP-" + expId.Value) : cod);
                        }
                    }
                }
            }

            int? plazoDias = null;
            DateTime? fechaPropuesta = null;
            var mPlazo = Regex.Match(texto, @"\b(?:t[eé]rmino|plazo)\s+de\s+(\d{1,3})\s+d[ií]as\b", RegexOptions.IgnoreCase);
            if (mPlazo.Success)
            {
                int d;
                if (int.TryParse(mPlazo.Groups[1].Value, out d) && d > 0 && d <= 365)
                {
                    plazoDias = d;
                    fechaPropuesta = fecha.Date.AddDays(d);
                }
            }

            using (var cmd = new SqlCommand(@"
                IF NOT EXISTS (SELECT 1 FROM dbo.LegalNotificacionesSatje WHERE MensajeUid = @Uid)
                INSERT INTO dbo.LegalNotificacionesSatje (MensajeUid, NumeroProceso, ExpedienteId, Titulo, Resumen, Remitente, FechaNotificacion, PlazoDetectadoDias, FechaLimitePropuesta, EnlaceUrl)
                VALUES (@Uid, @Proc, @Exp, @Tit, @Res, @Rem, @Fec, @Plz, @FecLim, @Url);", con))
            {
                cmd.Parameters.AddWithValue("@Uid", uid);
                cmd.Parameters.AddWithValue("@Proc", string.IsNullOrEmpty(numProceso) ? (object)DBNull.Value : numProceso);
                cmd.Parameters.AddWithValue("@Exp", expId.HasValue ? (object)expId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@Tit", titulo.Length > 255 ? titulo.Substring(0, 255) : titulo);
                cmd.Parameters.AddWithValue("@Res", resumen ?? "");
                cmd.Parameters.AddWithValue("@Rem", remitente ?? "");
                cmd.Parameters.AddWithValue("@Fec", fecha);
                cmd.Parameters.AddWithValue("@Plz", plazoDias.HasValue ? (object)plazoDias.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@FecLim", fechaPropuesta.HasValue ? (object)fechaPropuesta.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("@Url", enlace);
                return cmd.ExecuteNonQuery() > 0;
            }
        }

        private static void RegistrarAuditoria(SqlConnection con, string acc, string ent, int regId, string det)
        {
            try
            {
                using (var cmd = new SqlCommand(
                    "INSERT INTO dbo.LegalAuditoria (Usuario, Modulo, Accion, Entidad, RegistroId, Detalle, IpCliente, FechaEvento) VALUES ('SERVICIO_SATJE', 'LEGAL', @A, @E, @R, @D, '127.0.0.1', DATEADD(hour, -5, GETUTCDATE()))", con))
                {
                    cmd.Parameters.AddWithValue("@A", acc);
                    cmd.Parameters.AddWithValue("@E", ent);
                    cmd.Parameters.AddWithValue("@R", regId);
                    cmd.Parameters.AddWithValue("@D", det ?? "");
                    cmd.ExecuteNonQuery();
                }
            }
            catch { }
        }
    }
}
