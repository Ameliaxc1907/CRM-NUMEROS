using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Xml;

namespace AspxMvc.Legal.Datos
{
    /// <summary>
    /// Servicio de IA jurídica (Themis IA) sobre OpenAI API.
    /// Aplica reglas estrictas anti-alucinación, citas verificables, límites de derecho extranjero
    /// y salida estructurada en JSON para revisión obligatoria por abogada.
    /// </summary>
    public static class LegalAiService
    {
        private static readonly HttpClient Http = CrearHttpClient();
        private static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };

        private static HttpClient CrearHttpClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var client = new HttpClient { Timeout = TimeSpan.FromSeconds(75) };
            return client;
        }

        public static string ObtenerModeloConfigurado()
        {
            string m = (ConfigurationManager.AppSettings["OpenAI:Model"] ?? "").Trim();
            return string.IsNullOrEmpty(m) ? "gpt-4.1-mini" : m;
        }

        public static bool TieneApiKeyConfigurada()
        {
            string k = (ConfigurationManager.AppSettings["OpenAI:ApiKey"] ?? "").Trim();
            return !string.IsNullOrEmpty(k) && !k.Contains("aqui va");
        }

        public static string ExtraerTextoArchivo(byte[] bytes, string nombreArchivo)
        {
            if (bytes == null || bytes.Length == 0) return "";
            string ext = Path.GetExtension(nombreArchivo ?? "").ToLowerInvariant();
            if (ext == ".txt" || ext == ".csv" || ext == ".md" || ext == ".json")
                return Encoding.UTF8.GetString(bytes);
            if (ext != ".docx") return "";

            try
            {
                using (var ms = new MemoryStream(bytes))
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Read))
                {
                    var entry = zip.GetEntry("word/document.xml");
                    if (entry == null) return "";
                    using (var s = entry.Open())
                    {
                        var doc = new XmlDocument();
                        doc.Load(s);
                        var nsmgr = new XmlNamespaceManager(doc.NameTable);
                        nsmgr.AddNamespace("w", "http://schemas.openxmlformats.org/wordprocessingml/2006/main");
                        var sb = new StringBuilder();
                        var paras = doc.SelectNodes("//w:p", nsmgr);
                        if (paras != null)
                        {
                            foreach (XmlNode p in paras)
                            {
                                var line = new StringBuilder();
                                var ts = p.SelectNodes(".//w:t", nsmgr);
                                if (ts != null) foreach (XmlNode t in ts) line.Append(t.InnerText);
                                if (line.Length > 0) sb.AppendLine(line.ToString());
                            }
                        }
                        return sb.ToString();
                    }
                }
            }
            catch
            {
                return "";
            }
        }

        private static string ConstruirSystemPrompt()
        {
            return
                "Eres Themis IA, asistente jurídico interno de apoyo para abogadas de Números One. " +
                "REGLAS NO NEGOCIABLES:\n" +
                "1. Todo lo que produzcas es exclusivamente una SUGERENCIA O BORRADOR que debe revisar y aprobar una abogada; nunca es asesoramiento definitivo.\n" +
                "2. Responde ÚNICAMENTE con base en la información y documentos provistos en el contexto del usuario. Prohibido inventar artículos, leyes, sentencias, fechas o cláusulas.\n" +
                "3. Cada riesgo, diferencia, obligación o cita DEBE indicar su fuente exacta (nombre de documento, cláusula/sección o página; o norma con fuente, país y fecha de corte). Si algo no consta en las fuentes provistas, escribe literalmente: 'No verificable con la fuente provista'.\n" +
                "4. Sobre derecho extranjero: señala solo observaciones textuales o puntos a verificar y advierte explícitamente que NO reemplaza el criterio del profesional local.\n" +
                "5. Devuelve SIEMPRE un objeto JSON válido con exactamente estas claves:\n" +
                "{\n" +
                "  \"resumenEjecutivo\": \"string\",\n" +
                "  \"riesgos\": [{\"nivel\":\"ALTO|MEDIO|BAJO\",\"titulo\":\"string\",\"detalle\":\"string\",\"cita\":\"string\"}],\n" +
                "  \"clausulasAusentesOInconsistentes\": [{\"clausula\":\"string\",\"detalle\":\"string\",\"cita\":\"string\"}],\n" +
                "  \"diferenciasVersiones\": [{\"aspecto\":\"string\",\"antes\":\"string\",\"ahora\":\"string\",\"impacto\":\"string\"}],\n" +
                "  \"fechasYObligaciones\": [{\"fecha\":\"YYYY-MM-DD o texto\",\"obligacion\":\"string\",\"responsable\":\"string\",\"cita\":\"string\"}],\n" +
                "  \"borradorSugerido\": \"string\",\n" +
                "  \"fuentesCitadas\": [\"string\"],\n" +
                "  \"advertencias\": [\"string\"]\n" +
                "}";
        }

        public static async Task<string> ConsultarOpenAiJsonAsync(string modo, string contextoTexto, string instruccionUsuario)
        {
            string apiKey = (ConfigurationManager.AppSettings["OpenAI:ApiKey"] ?? "").Trim();
            if (string.IsNullOrEmpty(apiKey) || apiKey.Contains("aqui va"))
                throw new InvalidOperationException("Falta configurar OpenAI:ApiKey en Web.config.");

            string baseUrl = (ConfigurationManager.AppSettings["OpenAI:BaseUrl"] ?? "https://api.openai.com/v1/").Trim();
            if (!baseUrl.EndsWith("/")) baseUrl += "/";
            string model = ObtenerModeloConfigurado();

            string ctxRecortado = (contextoTexto ?? "").Trim();
            if (ctxRecortado.Length > 45000)
                ctxRecortado = ctxRecortado.Substring(0, 45000) + "\n[...CONTEXTO TRUNCADO POR LONGITUD...]";

            string userMsg =
                "MODO SOLICITADO: " + modo + "\n" +
                "INSTRUCCIÓN DE LA ABOGADA: " + (string.IsNullOrWhiteSpace(instruccionUsuario) ? "Analiza según el modo indicado." : instruccionUsuario) + "\n\n" +
                "=== CONTEXTO VERIFICABLE DEL SISTEMA ===\n" +
                (string.IsNullOrEmpty(ctxRecortado) ? "(Sin texto documental adjunto; indica 'No verificable con la fuente provista' si falta base.)" : ctxRecortado);

            var payload = new Dictionary<string, object>
            {
                ["model"] = model,
                ["temperature"] = 0.15,
                ["response_format"] = new Dictionary<string, object> { ["type"] = "json_object" },
                ["messages"] = new[]
                {
                    new Dictionary<string, object> { ["role"] = "system", ["content"] = ConstruirSystemPrompt() },
                    new Dictionary<string, object> { ["role"] = "user", ["content"] = userMsg }
                }
            };

            using (var req = new HttpRequestMessage(HttpMethod.Post, baseUrl + "chat/completions"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                req.Content = new StringContent(Json.Serialize(payload), Encoding.UTF8, "application/json");

                using (var resp = await Http.SendAsync(req).ConfigureAwait(false))
                {
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!resp.IsSuccessStatusCode)
                    {
                        string msgErr = "OpenAI respondió HTTP " + (int)resp.StatusCode;
                        try
                        {
                            var errObj = Json.Deserialize<Dictionary<string, object>>(body);
                            if (errObj != null && errObj.ContainsKey("error"))
                            {
                                var inner = errObj["error"] as Dictionary<string, object>;
                                if (inner != null && inner.ContainsKey("message"))
                                    msgErr += ": " + Convert.ToString(inner["message"]);
                            }
                        }
                        catch { }
                        throw new InvalidOperationException(msgErr);
                    }

                    var obj = Json.Deserialize<Dictionary<string, object>>(body);
                    var choices = (obj != null && obj.ContainsKey("choices")) ? obj["choices"] as ArrayList : null;
                    if (choices == null || choices.Count == 0)
                        throw new InvalidOperationException("OpenAI no devolvió respuestas.");

                    var first = choices[0] as Dictionary<string, object>;
                    var message = (first != null && first.ContainsKey("message")) ? first["message"] as Dictionary<string, object> : null;
                    string content = (message != null && message.ContainsKey("content")) ? Convert.ToString(message["content"]) : "";
                    if (string.IsNullOrWhiteSpace(content))
                        throw new InvalidOperationException("Respuesta vacía del modelo.");

                    return content.Trim();
                }
            }
        }
    }
}
