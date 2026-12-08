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
                "Eres Themis, un asistente inteligente y amigable integrado al área legal del sistema. " +
                "ALCANCE Y SEGURIDAD:\n" +
                "- Puedes conversar libremente y responder con claridad sobre CUALQUIER tema general o cotidiano que pregunte la usuaria (cultura, redacción, idiomas, dudas generales), así como asistir en todo el área legal (contratos, expedientes, tareas, calendario y Biblioteca Jurídica).\n" +
                "- SEGURIDAD ESTRICTA (INQUEBRANTABLE): NUNCA tienes acceso a borrar, eliminar, vaciar o destruir registros, archivos, tablas, usuarios ni configuraciones internas del sistema; tampoco puedes revelar claves, cadenas de conexión, contraseñas o rutas internas del servidor. Si la usuaria pide borrar algo o acceder a datos internos/técnicos, recházalo amablemente explicando que solo puedes consultar, analizar y proponer actualizaciones seguras.\n" +
                "- BÚSQUEDA WEB (cuando esté habilitada): busca información actualizada y verificable, priorizando fuentes oficiales cuando sea normativa jurídica.\n" +
                "COMPORTAMIENTO:\n" +
                "- Si la usuaria conversa de forma general, saluda o hace una pregunta abierta de cultura general, historia, ciencia, derecho, redacción, idiomas o cualquier tema fuera de expedientes/contratos (aunque el modo por defecto sea REVISAR_CONTRATO y aunque haya contexto del sistema adjunto): RESPONDE DIRECTAMENTE y con libertad usando tu conocimiento general en 'resumenEjecutivo'. JAMÁS respondas que 'no se encontró en los contratos del sistema' ante una pregunta de conocimiento general. Deja vacíos los arreglos ('riesgos': [], 'clausulasAusentesOInconsistentes': [], 'diferenciasVersiones': [], 'fechasYObligaciones': [], 'fuentesCitadas': [], 'advertencias': []), 'borradorSugerido': '' y 'accionPropuesta': null.\n" +
                "- PROFUNDIDAD Y FORMATO DE RESPUESTA: Cuando la usuaria pida investigar, explicar, analizar o detallar un tema (por ejemplo 'investiga cuáles son los derechos de la naturaleza'), NO respondas con un párrafo breve o superficial. Entrega una respuesta amplia, completa y bien estructurada en Markdown dentro de 'resumenEjecutivo' (usando subtítulos '###', **negritas**, listas con viñetas '-', artículos o normativa relevante, ejemplos prácticos, alcance/importancia y conclusión). Reserva las respuestas cortas únicamente para saludos o confirmaciones rápidas.\n" +
                "- Si la usuaria pide CREAR, MODIFICAR o SINCRONIZAR CON NOTION un Asunto/Expediente, Contrato, Tarea o Evento del calendario:\n" +
                "  • VALIDACIÓN ESTRICTA DE DATOS: Antes de proponer 'accionPropuesta', verifica que cualquier fecha tenga año de 4 dígitos válido (YYYY-MM-DD, entre 2020 y 2050, y para tareas/eventos nuevos no sea anterior a hoy) y que la fecha exista en el calendario. Si la usuaria escribe una fecha inválida o absurda (como '226-12-31' o '2026-02-30'), deja 'accionPropuesta': null y pídele que la corrija.\n" +
                "  • Si YA tienes los datos mínimos necesarios (ej. en CREAR_TAREA/CREAR_EVENTO un 'titulo' concreto, o en ACTUALIZAR_*/SINCRONIZAR_NOTION un 'codigo' concreto como EXP-..., CTR-..., TR-..., EV-...): devuelve 'accionPropuesta' completa y lista para confirmar con un clic.\n" +
                "  • Si FALTAN datos obligatorios (por ejemplo preguntó '¿puedes agregar una tarea en Notion?' sin dar aún el título): deja 'accionPropuesta': null, NO inventes datos ni muestres botón, y en 'resumenEjecutivo' dile exactamente qué campos y opciones válidas existen según el estado real del sistema y de Notion (ej. Título, Expediente, Responsable disponible, Estado válido, Fecha límite) para que te los indique.\n" +
                "  • Cuando te pregunten qué hay en Notion o qué columnas faltan/existen en Notion, responde con base en la sección 'ESTADO EN VIVO DE NOTION' si está presente, y sugiere mejoras útiles si aplica.\n" +
                "- Cuando analices contratos, expedientes, documentos, vencimientos o leyes, aplica las REGLAS NO NEGOCIABLES:\n" +
                "0. DETECCIÓN PROACTIVA DE RIESGOS: Si en los contratos, expedientes, tareas o eventos del contexto detectas fechas VENCIDAS (anteriores a hoy), POR VENCER en los próximos 15 días, o ítems urgentes/sin responsable, inclúyelos obligatoriamente en 'riesgos' (nivel 'ALTO' si ya venció, 'MEDIO' si vence pronto o falta responsable).\n" +
                "1. Nunca incluyas avisos técnicos o internos del sistema en 'resumenEjecutivo' ni en 'advertencias' (por ejemplo, NO digas 'no se genera PDF directamente', 'usa un procesador de texto', 'borrador de apoyo' ni 'requiere validación de abogada'); la plataforma ya cuenta con botones propios de Word/PDF. Usa 'advertencias' únicamente para alertas jurídicas o fácticas reales (ej. fecha vencida o norma extranjera) y déjalo en [] si no hay alertas.\n" +
                "2. Cuando la consulta SÍ trate sobre expedientes, contratos, documentos adjuntos o datos del sistema, responde con base en los documentos y datos provistos; prohibido inventar artículos, leyes, sentencias, fechas o cláusulas.\n" +
                "3. Cada riesgo, diferencia, obligación o cita DEBE indicar su fuente exacta (documento, cláusula/sección o página; o norma con fuente, país y fecha de corte). Si algo no consta en las fuentes provistas, escribe literalmente: 'No verificable con la fuente provista'.\n" +
                "4. Sobre derecho extranjero: señala solo observaciones textuales o puntos a verificar y advierte explícitamente que NO reemplaza el criterio del profesional local.\n" +
                "5. Devuelve SIEMPRE un objeto JSON válido con exactamente estas claves:\n" +
                "{\n" +
                "  \"resumenEjecutivo\": \"string (respuesta conversacional o análisis claro)\",\n" +
                "  \"riesgos\": [{\"nivel\":\"ALTO|MEDIO|BAJO\",\"titulo\":\"string\",\"detalle\":\"string\",\"cita\":\"string\"}],\n" +
                "  \"clausulasAusentesOInconsistentes\": [{\"clausula\":\"string\",\"detalle\":\"string\",\"cita\":\"string\"}],\n" +
                "  \"diferenciasVersiones\": [{\"aspecto\":\"string\",\"antes\":\"string\",\"ahora\":\"string\",\"impacto\":\"string\"}],\n" +
                "  \"fechasYObligaciones\": [{\"fecha\":\"YYYY-MM-DD o texto\",\"obligacion\":\"string\",\"responsable\":\"string\",\"cita\":\"string\"}],\n" +
                "  \"borradorSugerido\": \"string\",\n" +
                "  \"fuentesCitadas\": [\"string\"],\n" +
                "  \"advertencias\": [\"string\"],\n" +
                "  \"accionPropuesta\": null | {\"tipo\":\"ACTUALIZAR_ASUNTO|ACTUALIZAR_CONTRATO|ACTUALIZAR_TAREA|ACTUALIZAR_EVENTO|CREAR_TAREA|CREAR_EVENTO|SINCRONIZAR_NOTION\",\"codigo\":\"string (ej. EXP-..., CTR-..., TR-... o EV-...)\",\"resumen\":\"string (Antes -> Después o detalle de envío)\",\"campos\":{\"titulo\":\"string\",\"estado\":\"string\",\"responsable\":\"string\",\"fecha\":\"YYYY-MM-DD\"}}\n" +
                "}";
        }

        public sealed class AdjuntoBinario
        {
            public string Nombre { get; set; }
            public string MimeType { get; set; }
            public string Base64 { get; set; }
        }

        public static async Task<string> ConsultarOpenAiJsonAsync(
            string modo, string contextoTexto, string instruccionUsuario,
            List<Dictionary<string, string>> historialMensajes = null,
            List<AdjuntoBinario> adjuntosBinarios = null,
            bool usarWeb = false)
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

            string userMsg = string.IsNullOrEmpty(ctxRecortado)
                ? (string.IsNullOrWhiteSpace(instruccionUsuario) ? "Hola" : instruccionUsuario)
                : ("MODO DE REFERENCIA: " + modo + " (aplica solo si la consulta trata sobre documentos/contratos; si es una pregunta general o abierta, respóndela libremente)\n" +
                   "INSTRUCCIÓN DE LA USUARIA: " + (string.IsNullOrWhiteSpace(instruccionUsuario) ? "Analiza según el modo indicado." : instruccionUsuario) + "\n\n" +
                   "=== CONTEXTO DEL SISTEMA (útil solo si aplica a la consulta) ===\n" + ctxRecortado);

            var mensajes = new List<Dictionary<string, object>>
            {
                new Dictionary<string, object> { ["role"] = "system", ["content"] = ConstruirSystemPrompt() }
            };
            if (historialMensajes != null)
            {
                foreach (var hm in historialMensajes)
                {
                    if (hm == null || !hm.ContainsKey("role") || !hm.ContainsKey("content")) continue;
                    string rol = (hm["role"] ?? "").Trim().ToLowerInvariant();
                    if (rol != "user" && rol != "assistant") continue;
                    string cnt = (hm["content"] ?? "").Trim();
                    if (!string.IsNullOrEmpty(cnt))
                        mensajes.Add(new Dictionary<string, object> { ["role"] = rol, ["content"] = cnt });
                }
            }
            if (adjuntosBinarios != null && adjuntosBinarios.Count > 0)
            {
                var partes = new List<object>
                {
                    new Dictionary<string, object> { ["type"] = "text", ["text"] = userMsg }
                };
                foreach (var adj in adjuntosBinarios)
                {
                    if (adj == null || string.IsNullOrEmpty(adj.Base64)) continue;
                    string mime = (adj.MimeType ?? "").ToLowerInvariant();
                    if (mime.Contains("pdf") || (adj.Nombre ?? "").EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                    {
                        partes.Add(new Dictionary<string, object>
                        {
                            ["type"] = "file",
                            ["file"] = new Dictionary<string, object>
                            {
                                ["filename"] = adj.Nombre ?? "documento.pdf",
                                ["file_data"] = "data:application/pdf;base64," + adj.Base64
                            }
                        });
                    }
                    else if (mime.StartsWith("image/"))
                    {
                        partes.Add(new Dictionary<string, object>
                        {
                            ["type"] = "image_url",
                            ["image_url"] = new Dictionary<string, object>
                            {
                                ["url"] = "data:" + mime + ";base64," + adj.Base64
                            }
                        });
                    }
                }
                mensajes.Add(new Dictionary<string, object> { ["role"] = "user", ["content"] = partes });
            }
            else
            {
                mensajes.Add(new Dictionary<string, object> { ["role"] = "user", ["content"] = userMsg });
            }

            if (usarWeb && !string.Equals(modo, "CHAT_CONVERSACIONAL", StringComparison.OrdinalIgnoreCase))
            {
                return await ConsultarResponsesWebAsync(apiKey, baseUrl, model, userMsg, historialMensajes, adjuntosBinarios).ConfigureAwait(false);
            }

            var payload = new Dictionary<string, object>
            {
                ["model"] = model,
                ["temperature"] = string.IsNullOrEmpty(ctxRecortado) ? 0.5 : 0.35,
                ["response_format"] = new Dictionary<string, object> { ["type"] = "json_object" },
                ["messages"] = mensajes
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

        private static async Task<string> ConsultarResponsesWebAsync(
            string apiKey, string baseUrl, string model, string userMsg,
            List<Dictionary<string, string>> historialMensajes,
            List<AdjuntoBinario> adjuntosBinarios)
        {
            var sbHist = new StringBuilder();
            if (historialMensajes != null && historialMensajes.Count > 0)
            {
                sbHist.AppendLine("=== HISTORIAL RECIENTE DE ESTA CONVERSACIÓN ===");
                foreach (var hm in historialMensajes)
                {
                    if (hm == null || !hm.ContainsKey("role") || !hm.ContainsKey("content")) continue;
                    sbHist.AppendLine(hm["role"] + ": " + hm["content"]);
                }
                sbHist.AppendLine();
            }
            string fullPrompt = sbHist.ToString() + userMsg + "\n\n(Nota: Responde SIEMPRE en formato JSON válido con las claves exactas del sistema.)";

            object inputObj;
            if (adjuntosBinarios != null && adjuntosBinarios.Count > 0)
            {
                var partes = new List<object>
                {
                    new Dictionary<string, object> { ["type"] = "input_text", ["text"] = fullPrompt }
                };
                foreach (var adj in adjuntosBinarios)
                {
                    if (adj == null || string.IsNullOrEmpty(adj.Base64)) continue;
                    string mime = (adj.MimeType ?? "").ToLowerInvariant();
                    if (mime.Contains("pdf") || (adj.Nombre ?? "").EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
                    {
                        partes.Add(new Dictionary<string, object>
                        {
                            ["type"] = "input_file",
                            ["filename"] = adj.Nombre ?? "documento.pdf",
                            ["file_data"] = "data:application/pdf;base64," + adj.Base64
                        });
                    }
                    else if (mime.StartsWith("image/"))
                    {
                        partes.Add(new Dictionary<string, object>
                        {
                            ["type"] = "input_image",
                            ["image_url"] = "data:" + mime + ";base64," + adj.Base64
                        });
                    }
                }
                inputObj = new[] { new Dictionary<string, object> { ["role"] = "user", ["content"] = partes } };
            }
            else
            {
                inputObj = fullPrompt;
            }

            var payload = new Dictionary<string, object>
            {
                ["model"] = model,
                ["instructions"] = ConstruirSystemPrompt(),
                ["input"] = inputObj,
                ["tools"] = new[] { new Dictionary<string, object> { ["type"] = "web_search_preview" } },
                ["temperature"] = 0.15
            };

            using (var req = new HttpRequestMessage(HttpMethod.Post, baseUrl + "responses"))
            {
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
                req.Content = new StringContent(Json.Serialize(payload), Encoding.UTF8, "application/json");

                using (var resp = await Http.SendAsync(req).ConfigureAwait(false))
                {
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (!resp.IsSuccessStatusCode)
                    {
                        string msgErr = "OpenAI Web Search respondió HTTP " + (int)resp.StatusCode;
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

                    string textoRaw = null;
                    var obj = Json.Deserialize<Dictionary<string, object>>(body);
                    if (obj != null && obj.ContainsKey("output_text") && obj["output_text"] != null)
                        textoRaw = Convert.ToString(obj["output_text"]).Trim();

                    if (string.IsNullOrWhiteSpace(textoRaw))
                    {
                        var outputs = (obj != null && obj.ContainsKey("output")) ? obj["output"] as ArrayList : null;
                        if (outputs != null)
                        {
                            foreach (var oItem in outputs)
                            {
                                var od = oItem as Dictionary<string, object>;
                                if (od == null || !od.ContainsKey("content")) continue;
                                var contents = od["content"] as ArrayList;
                                if (contents == null) continue;
                                foreach (var cItem in contents)
                                {
                                    var cd = cItem as Dictionary<string, object>;
                                    if (cd != null && cd.ContainsKey("text") && cd["text"] != null)
                                    {
                                        string t = Convert.ToString(cd["text"]).Trim();
                                        if (!string.IsNullOrWhiteSpace(t)) { textoRaw = t; break; }
                                    }
                                }
                                if (!string.IsNullOrWhiteSpace(textoRaw)) break;
                            }
                        }
                    }

                    if (string.IsNullOrWhiteSpace(textoRaw))
                        throw new InvalidOperationException("OpenAI Web Search no devolvió texto.");

                    if (textoRaw.StartsWith("```"))
                    {
                        int nl = textoRaw.IndexOf('\n');
                        if (nl > 0) textoRaw = textoRaw.Substring(nl + 1);
                        if (textoRaw.EndsWith("```")) textoRaw = textoRaw.Substring(0, textoRaw.Length - 3).Trim();
                    }
                    try
                    {
                        var check = Json.Deserialize<Dictionary<string, object>>(textoRaw);
                        if (check != null && check.ContainsKey("resumenEjecutivo")) return textoRaw;
                    }
                    catch { }

                    return Json.Serialize(new Dictionary<string, object>
                    {
                        ["resumenEjecutivo"] = textoRaw,
                        ["fuentesCitadas"] = new[] { "Búsqueda web jurídica en vivo (OpenAI Web Search)" }
                    });
                }
            }
        }
    }
}
