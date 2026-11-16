using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace AspxMvc.GestionTributaria
{
    internal static class Cliente360NotasHtml
    {
        internal const int MaximoTextoPlano = 2000;
        internal const int MaximoHtmlSaneado = 12000;

        private static readonly HashSet<string> EtiquetasPermitidas = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "p", "br", "h3", "h4", "strong", "b", "em", "i", "u",
            "ul", "ol", "li", "table", "thead", "tbody", "tr", "th", "td"
        };

        private static readonly HashSet<string> EtiquetasVacias = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "br"
        };

        private static readonly Regex RxComentarios = new Regex(@"<!--[\s\S]*?-->|<!\[if[\s\S]*?<!\[endif\]>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RxBloquesPeligrosos = new Regex(@"<\s*(script|style|iframe|object|embed|svg|xml|form|noscript|template)\b[^>]*>[\s\S]*?<\s*/\s*\1\s*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RxEtiquetasAutoCierrePeligrosas = new Regex(@"<\s*(script|style|iframe|object|embed|svg|img|input|button|select|textarea|link|meta|base)\b[^>]*\/?>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RxToken = new Regex(@"<[^>]*>", RegexOptions.Compiled);
        private static readonly Regex RxAtributoSpan = new Regex(@"\b(colspan|rowspan)\s*=\s*(?:""(\d{1,2})""|'(\d{1,2})'|(\d{1,2}))", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RxSaltoBloque = new Regex(@"<\s*/\s*(p|h3|h4|li|tr)\s*>|<\s*br\s*/?\s*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RxCeldaFin = new Regex(@"<\s*/\s*(td|th)\s*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex RxEtiqueta = new Regex(@"<[^>]+>", RegexOptions.Compiled);
        private static readonly Regex RxMultiEspacios = new Regex(@"[ \t]{2,}", RegexOptions.Compiled);
        private static readonly Regex RxMultiSaltos = new Regex(@"\n{3,}", RegexOptions.Compiled);

        internal static void PrepararNota(string resumenTexto, string resumenHtml, out string textoPlano, out string htmlSaneado)
        {
            if (!string.IsNullOrWhiteSpace(resumenHtml))
            {
                string limpio = SanearHtml(resumenHtml);
                string extraido = ExtraerTextoPlano(limpio);

                if (string.IsNullOrWhiteSpace(extraido))
                {
                    textoPlano = string.IsNullOrWhiteSpace(resumenTexto) ? null : resumenTexto.Trim();
                    htmlSaneado = null;
                }
                else
                {
                    textoPlano = extraido;
                    htmlSaneado = ContineFormatoEnriquecido(limpio) ? limpio : null;
                }
            }
            else
            {
                textoPlano = string.IsNullOrWhiteSpace(resumenTexto) ? null : resumenTexto.Trim();
                htmlSaneado = null;
            }

            if (string.IsNullOrWhiteSpace(textoPlano))
                throw new InvalidOperationException("Revise el campo resumen. Es obligatorio completar el contenido de la nota.");

            if (textoPlano.Length > MaximoTextoPlano)
                throw new InvalidOperationException("El contenido de la nota supera el límite de " + MaximoTextoPlano + " caracteres de texto.");

            if (htmlSaneado != null && htmlSaneado.Length > MaximoHtmlSaneado)
                throw new InvalidOperationException("El formato de la nota supera el límite de " + MaximoHtmlSaneado + " caracteres HTML.");
        }

        internal static string SanearHtml(string htmlCrudo)
        {
            if (string.IsNullOrWhiteSpace(htmlCrudo)) return string.Empty;

            string trabajo = RxComentarios.Replace(htmlCrudo, string.Empty);
            trabajo = RxBloquesPeligrosos.Replace(trabajo, string.Empty);
            trabajo = RxEtiquetasAutoCierrePeligrosas.Replace(trabajo, string.Empty);

            var sb = new StringBuilder(trabajo.Length);
            var pila = new Stack<string>();
            int cursor = 0;

            foreach (Match m in RxToken.Matches(trabajo))
            {
                if (m.Index > cursor)
                    EscribirTextoSeguro(sb, trabajo.Substring(cursor, m.Index - cursor));

                cursor = m.Index + m.Length;
                string token = m.Value;
                if (token.Length < 3 || token.StartsWith("<!", StringComparison.Ordinal) || token.StartsWith("<?", StringComparison.Ordinal))
                    continue;

                bool esCierre = token[1] == '/';
                string cuerpo = token.Substring(esCierre ? 2 : 1, token.Length - (esCierre ? 3 : 2)).Trim();
                if (cuerpo.EndsWith("/", StringComparison.Ordinal))
                    cuerpo = cuerpo.Substring(0, cuerpo.Length - 1).Trim();

                if (string.IsNullOrEmpty(cuerpo)) continue;

                int sep = cuerpo.IndexOfAny(new[] { ' ', '\t', '\r', '\n' });
                string nombreCrudo = sep >= 0 ? cuerpo.Substring(0, sep) : cuerpo;
                string attrsCrudos = sep >= 0 ? cuerpo.Substring(sep + 1) : string.Empty;
                string nombre = MapearEtiqueta(nombreCrudo);
                if (nombre == null || !EtiquetasPermitidas.Contains(nombre))
                    continue;

                if (EtiquetasVacias.Contains(nombre))
                {
                    if (!esCierre) sb.Append("<br />");
                    continue;
                }

                if (esCierre)
                {
                    CerrarHasta(sb, pila, nombre);
                }
                else
                {
                    string attrsSeguros = (nombre == "td" || nombre == "th") ? ExtraerAtributosCelda(attrsCrudos) : string.Empty;
                    sb.Append('<').Append(nombre).Append(attrsSeguros).Append('>');
                    pila.Push(nombre);
                }
            }

            if (cursor < trabajo.Length)
                EscribirTextoSeguro(sb, trabajo.Substring(cursor));

            while (pila.Count > 0)
                sb.Append("</").Append(pila.Pop()).Append('>');

            return sb.ToString().Trim();
        }

        internal static string ExtraerTextoPlano(string htmlSaneado)
        {
            if (string.IsNullOrWhiteSpace(htmlSaneado)) return string.Empty;

            string texto = RxCeldaFin.Replace(htmlSaneado, " | ");
            texto = RxSaltoBloque.Replace(texto, "\n");
            texto = RxEtiqueta.Replace(texto, string.Empty);
            texto = WebUtility.HtmlDecode(texto);
            texto = texto.Replace('\u00A0', ' ').Replace("\r\n", "\n").Replace('\r', '\n');

            var lineas = texto.Split('\n');
            var resultado = new StringBuilder(texto.Length);
            for (int i = 0; i < lineas.Length; i++)
            {
                string linea = RxMultiEspacios.Replace(lineas[i], " ").Trim();
                if (linea.EndsWith("|", StringComparison.Ordinal) && linea.Length > 1)
                    linea = linea.Substring(0, linea.Length - 1).TrimEnd();
                if (i > 0) resultado.Append('\n');
                resultado.Append(linea);
            }

            return RxMultiSaltos.Replace(resultado.ToString(), "\n\n").Trim();
        }

        internal static string RenderizarParaVista(object htmlObj, object textoObj)
        {
            string html = Convert.ToString(htmlObj);
            if (!string.IsNullOrWhiteSpace(html))
            {
                string saneado = SanearHtml(html);
                if (!string.IsNullOrWhiteSpace(ExtraerTextoPlano(saneado)))
                    return saneado;
            }

            string texto = Convert.ToString(textoObj) ?? string.Empty;
            return WebUtility.HtmlEncode(texto).Replace("\r\n", "\n").Replace("\r", "\n").Replace("\n", "<br />");
        }

        private static bool ContineFormatoEnriquecido(string htmlSaneado)
        {
            return !string.IsNullOrWhiteSpace(htmlSaneado) && htmlSaneado.IndexOf('<') >= 0;
        }

        private static string MapearEtiqueta(string nombreCrudo)
        {
            if (string.IsNullOrWhiteSpace(nombreCrudo)) return null;
            string n = nombreCrudo.Trim().ToLowerInvariant();
            if (n.IndexOf(':') >= 0) return null; // Etiquetas XML/Office como o:p o w:sdt
            switch (n)
            {
                case "h1":
                case "h2":
                    return "h3";
                case "h5":
                case "h6":
                    return "h4";
                case "div":
                    return "p";
                default:
                    return n;
            }
        }

        private static string ExtraerAtributosCelda(string attrsCrudos)
        {
            if (string.IsNullOrWhiteSpace(attrsCrudos)) return string.Empty;
            var sb = new StringBuilder();
            var vistos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match m in RxAtributoSpan.Matches(attrsCrudos))
            {
                string attr = m.Groups[1].Value.ToLowerInvariant();
                if (!vistos.Add(attr)) continue;
                string numTxt = m.Groups[2].Success ? m.Groups[2].Value : (m.Groups[3].Success ? m.Groups[3].Value : m.Groups[4].Value);
                int val;
                if (int.TryParse(numTxt, NumberStyles.Integer, CultureInfo.InvariantCulture, out val) && val >= 2 && val <= 10)
                    sb.Append(' ').Append(attr).Append("=\"").Append(val.ToString(CultureInfo.InvariantCulture)).Append('"');
            }
            return sb.ToString();
        }

        private static void CerrarHasta(StringBuilder sb, Stack<string> pila, string objetivo)
        {
            if (!pila.Contains(objetivo)) return;
            while (pila.Count > 0)
            {
                string tope = pila.Pop();
                sb.Append("</").Append(tope).Append('>');
                if (string.Equals(tope, objetivo, StringComparison.OrdinalIgnoreCase)) break;
            }
        }

        private static void EscribirTextoSeguro(StringBuilder sb, string segmento)
        {
            if (string.IsNullOrEmpty(segmento)) return;
            string decodificado = WebUtility.HtmlDecode(segmento);
            for (int i = 0; i < decodificado.Length; i++)
            {
                char ch = decodificado[i];
                switch (ch)
                {
                    case '&': sb.Append("&amp;"); break;
                    case '<': sb.Append("&lt;"); break;
                    case '>': sb.Append("&gt;"); break;
                    case '"': sb.Append("&quot;"); break;
                    case '\'': sb.Append("&#39;"); break;
                    default: sb.Append(ch); break;
                }
            }
        }
    }
}
