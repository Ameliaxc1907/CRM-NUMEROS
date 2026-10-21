using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;

namespace AspxMvc.Clases
{
    internal sealed class EfactEvidenciaResultado
    {
        internal bool Valida { get; set; }
        internal string Mensaje { get; set; }
        internal string TipoMime { get; set; }
        internal byte[] Datos { get; set; }
        internal string Extension { get; set; }
        internal bool PermiteVistaPrevia { get; set; }
    }

    internal static class EfactEvidenciaValidacion
    {
        // Cotas defensivas locales, no límites contractuales del proveedor.
        internal const int MaximoBytes = 8 * 1024 * 1024;
        private const int MaximaDimension = 4096;
        private const string NamespaceSvg = "http://www.w3.org/2000/svg";
        private static readonly HashSet<string> ElementosSvg = new HashSet<string>(StringComparer.Ordinal)
        {
            "svg", "g", "path", "rect", "circle", "ellipse", "line", "polyline", "polygon", "text", "tspan",
            "defs", "linearGradient", "radialGradient", "stop", "clipPath", "title", "desc",
            "filter", "feDropShadow", "feGaussianBlur", "feOffset", "feBlend", "style"
        };
        private static readonly HashSet<string> AtributosSvg = new HashSet<string>(StringComparer.Ordinal)
        {
            "viewBox", "width", "height", "x", "y", "x1", "x2", "y1", "y2", "cx", "cy", "r", "rx", "ry",
            "fx", "fy", "fill", "stroke", "stroke-width", "stroke-linecap", "stroke-linejoin", "opacity",
            "fill-opacity", "stroke-opacity", "fill-rule", "clip-rule", "id", "transform", "d", "points",
            "version", "font-size", "font-family", "font-weight", "text-anchor", "offset", "stop-color",
            "stop-opacity", "gradientUnits", "gradientTransform", "preserveAspectRatio",
            "filter", "dx", "dy", "stdDeviation", "flood-color", "flood-opacity", "class", "style"
        };

        internal static EfactEvidenciaResultado ValidarImagen(string contenido)
        {
            if (string.IsNullOrWhiteSpace(contenido))
                return Rechazar("La evidencia está vacía.");

            if (contenido.Length > ((MaximoBytes + 2) / 3) * 4 + 128)
                return Rechazar("La evidencia está vacía o supera el límite local de 8 MiB.");

            int separador = contenido.IndexOf(',');
            string encabezado = null;
            string mime = null;
            string base64;

            if (separador >= 0)
            {
                if (separador > 50) return Rechazar("La evidencia debe ser una imagen Base64 con tipo explícito.");
                encabezado = contenido.Substring(0, separador).Trim();
                mime = encabezado.Equals("data:image/png;base64", StringComparison.OrdinalIgnoreCase) ? "image/png"
                    : (encabezado.Equals("data:image/jpeg;base64", StringComparison.OrdinalIgnoreCase) || encabezado.Equals("data:image/jpg;base64", StringComparison.OrdinalIgnoreCase)) ? "image/jpeg"
                    : encabezado.Equals("data:image/svg+xml;base64", StringComparison.OrdinalIgnoreCase) ? "image/svg+xml"
                    : encabezado.Equals("data:application/pdf;base64", StringComparison.OrdinalIgnoreCase) ? "application/pdf" : null;

                if (mime == null) return Rechazar("El formato de evidencia no está permitido.");
                base64 = contenido.Substring(separador + 1).Trim();
                while (base64.StartsWith("data:", StringComparison.OrdinalIgnoreCase) && base64.IndexOf(',') >= 0)
                {
                    int sep2 = base64.IndexOf(',');
                    base64 = base64.Substring(sep2 + 1).Trim();
                }
            }
            else
            {
                base64 = contenido.Trim();
            }

            if (base64.Length == 0 || base64.Length % 4 != 0 || base64.Any(char.IsWhiteSpace))
                return Rechazar("La evidencia no contiene Base64 canónico.");

            byte[] datos;
            try { datos = Convert.FromBase64String(base64); }
            catch (FormatException) { return Rechazar("La evidencia no contiene Base64 válido."); }

            if (datos.Length == 0 || datos.Length > MaximoBytes || Convert.ToBase64String(datos) != base64)
                return Rechazar("La evidencia supera el límite local o no tiene un formato canónico.");

            if (mime == null)
            {
                if (datos.Length >= 8 && datos[0] == 137 && datos[1] == 80 && datos[2] == 78 && datos[3] == 71
                    && datos[4] == 13 && datos[5] == 10 && datos[6] == 26 && datos[7] == 10)
                {
                    mime = "image/png";
                }
                else if (datos.Length >= 3 && datos[0] == 255 && datos[1] == 216 && datos[2] == 255)
                {
                    mime = "image/jpeg";
                }
                else if (datos.Length >= 4 && datos[0] == 37 && datos[1] == 80 && datos[2] == 68 && datos[3] == 70)
                {
                    mime = "application/pdf";
                }
                else if (datos.Length >= 4 && datos[0] == 60)
                {
                    mime = "image/svg+xml";
                }
                else
                {
                    return Rechazar("El formato de evidencia no está permitido.");
                }
            }

            if (mime == "application/pdf")
            {
                if (datos.Length < 8 || datos[0] != 37 || datos[1] != 80 || datos[2] != 68 || datos[3] != 70 || datos[4] != 45)
                    return Rechazar("El archivo no es un documento PDF válido.");
                return new EfactEvidenciaResultado
                {
                    Valida = true,
                    TipoMime = mime,
                    Datos = datos,
                    Extension = ".pdf",
                    PermiteVistaPrevia = false,
                    Mensaje = "Evidencia PDF validada."
                };
            }

            bool esSvg = mime == "image/svg+xml";
            if (!(esSvg ? ValidarSvg(datos) : ValidarRaster(datos, mime)))
                return Rechazar("La evidencia contiene un formato inválido, contenido activo o referencias no permitidas.");

            return new EfactEvidenciaResultado
            {
                Valida = true,
                TipoMime = mime,
                Datos = datos,
                Extension = esSvg ? ".svg" : mime == "image/png" ? ".png" : ".jpg",
                PermiteVistaPrevia = true,
                Mensaje = esSvg ? "Evidencia SVG validada para visualización segura y descarga privada." : "Evidencia de imagen validada."
            };
        }

        internal static string LimpiarDataUrl(string contenido, string mimeDefault = "image/png")
        {
            if (string.IsNullOrWhiteSpace(contenido)) return string.Empty;
            string s = contenido.Trim();
            while (s.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                int c = s.IndexOf(',');
                if (c < 0) break;
                string header = s.Substring(0, c);
                if (header.IndexOf("image/jpeg", StringComparison.OrdinalIgnoreCase) >= 0 || header.IndexOf("image/jpg", StringComparison.OrdinalIgnoreCase) >= 0)
                    mimeDefault = "image/jpeg";
                else if (header.IndexOf("image/png", StringComparison.OrdinalIgnoreCase) >= 0)
                    mimeDefault = "image/png";
                else if (header.IndexOf("image/svg", StringComparison.OrdinalIgnoreCase) >= 0)
                    mimeDefault = "image/svg+xml";
                else if (header.IndexOf("application/pdf", StringComparison.OrdinalIgnoreCase) >= 0)
                    mimeDefault = "application/pdf";
                s = s.Substring(c + 1).Trim();
            }
            return "data:" + mimeDefault + ";base64," + s;
        }

        internal static string ExtraerBase64Puro(string contenido)
        {
            if (string.IsNullOrWhiteSpace(contenido)) return string.Empty;
            string s = contenido.Trim();
            while (s.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                int c = s.IndexOf(',');
                if (c < 0) break;
                s = s.Substring(c + 1).Trim();
            }
            return s;
        }

        private static bool ValidarRaster(byte[] datos, string mime)
        {
            int ancho, alto;
            if (mime == "image/png")
            {
                byte[] firma = { 137, 80, 78, 71, 13, 10, 26, 10 };
                if (datos.Length < 45 || !datos.Take(8).SequenceEqual(firma) || Entero(datos, 8) != 13
                    || datos[12] != 73 || datos[13] != 72 || datos[14] != 68 || datos[15] != 82
                    || Entero(datos, datos.Length - 12) != 0 || datos[datos.Length - 8] != 73
                    || datos[datos.Length - 7] != 69 || datos[datos.Length - 6] != 78 || datos[datos.Length - 5] != 68)
                    return false;
                if (!EstructuraPng(datos)) return false;
                ancho = Entero(datos, 16); alto = Entero(datos, 20);
            }
            else if (!DimensionesJpeg(datos, out ancho, out alto)) return false;
            if (ancho <= 0 || alto <= 0 || ancho > MaximaDimension || alto > MaximaDimension) return false;
            try
            {
                using (var stream = new MemoryStream(datos, false))
                using (var imagen = Image.FromStream(stream, false, true))
                    return imagen.Width == ancho && imagen.Height == alto
                        && imagen.RawFormat.Guid == (mime == "image/png" ? ImageFormat.Png.Guid : ImageFormat.Jpeg.Guid);
            }
            catch (ArgumentException) { return false; }
            catch (OutOfMemoryException) { return false; }
            catch (System.Runtime.InteropServices.ExternalException) { return false; }
        }

        private static int Entero(byte[] datos, int inicio)
        {
            if (inicio < 0 || inicio > datos.Length - 4 || datos[inicio] > 127) return -1;
            return (datos[inicio] << 24) | (datos[inicio + 1] << 16) | (datos[inicio + 2] << 8) | datos[inicio + 3];
        }

        private static bool EstructuraPng(byte[] datos)
        {
            int indice = 8; bool cabecera = false, contenido = false;
            while (indice <= datos.Length - 12)
            {
                int longitud = Entero(datos, indice);
                if (longitud < 0 || longitud > datos.Length - indice - 12) return false;
                string tipo = System.Text.Encoding.ASCII.GetString(datos, indice + 4, 4);
                if (!cabecera) { if (tipo != "IHDR" || longitud != 13) return false; cabecera = true; }
                else if (tipo == "IHDR") return false;
                else if (tipo == "IDAT") contenido = true;
                else if (tipo == "IEND") return contenido && longitud == 0 && indice + 12 == datos.Length;
                else if (!new[] { "PLTE", "tRNS", "pHYs", "gAMA", "cHRM", "sRGB", "tEXt" }.Contains(tipo)) return false;
                // No aceptar perfiles o metadatos comprimidos que puedan expandirse antes de decodificar la imagen.
                indice += longitud + 12;
            }
            return false;
        }

        private static bool DimensionesJpeg(byte[] datos, out int ancho, out int alto)
        {
            ancho = alto = 0;
            if (datos.Length < 12 || datos[0] != 255 || datos[1] != 216
                || datos[datos.Length - 2] != 255 || datos[datos.Length - 1] != 217) return false;
            int indice = 2; bool cabecera = false, escaneo = false;
            while (indice < datos.Length)
            {
                if (datos[indice++] != 255) return false;
                while (indice < datos.Length && datos[indice] == 255) indice++;
                if (indice >= datos.Length) return false;
                int marca = datos[indice++];
                if (marca == 217) return cabecera && escaneo && indice == datos.Length;
                if (marca == 216 || marca == 0 || indice > datos.Length - 2) return false;
                int longitud = (datos[indice] << 8) | datos[indice + 1];
                if (longitud < 2 || longitud > datos.Length - indice) return false;
                if (marca >= 192 && marca <= 207 && marca != 196 && marca != 200 && marca != 204)
                {
                    if (cabecera || longitud < 8) return false;
                    alto = (datos[indice + 3] << 8) | datos[indice + 4];
                    ancho = (datos[indice + 5] << 8) | datos[indice + 6];
                    if (ancho <= 0 || alto <= 0 || ancho > MaximaDimension || alto > MaximaDimension) return false;
                    cabecera = true;
                }
                indice += longitud;
                if (marca == 218)
                {
                    if (!cabecera) return false;
                    escaneo = true;
                    while (indice < datos.Length - 1)
                    {
                        if (datos[indice] != 255) { indice++; continue; }
                        int siguiente = indice + 1;
                        while (siguiente < datos.Length && datos[siguiente] == 255) siguiente++;
                        if (siguiente >= datos.Length) return false;
                        int codigo = datos[siguiente];
                        if (codigo == 0 || (codigo >= 208 && codigo <= 215)) { indice = siguiente + 1; continue; }
                        break;
                    }
                }
            }
            return false;
        }

        private static bool ValidarSvg(byte[] datos)
        {
            var ajustes = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
                MaxCharactersInDocument = MaximoBytes, MaxCharactersFromEntities = 0, IgnoreComments = false };
            try
            {
                using (var stream = new MemoryStream(datos, false))
                using (var lector = XmlReader.Create(stream, ajustes))
                {
                    int nodos = 0; bool raiz = false;
                    var defsIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    var urlRefs = new List<string>();
                    bool dentroDefs = false;

                    while (lector.Read())
                    {
                        if (++nodos > 10000 || lector.Depth > 32 || lector.NodeType == XmlNodeType.ProcessingInstruction
                            || lector.NodeType == XmlNodeType.DocumentType || lector.NodeType == XmlNodeType.EntityReference) return false;
                        if (lector.NodeType == XmlNodeType.Text || lector.NodeType == XmlNodeType.CDATA)
                        {
                            string t = (lector.Value ?? string.Empty).ToLowerInvariant();
                            if (new[] { "javascript:", "vbscript:", "@import", "expression", "url(http", "url(//", "url(data:" }.Any(t.Contains)) return false;
                            continue;
                        }
                        if (lector.NodeType == XmlNodeType.EndElement && lector.LocalName == "defs")
                        {
                            dentroDefs = false;
                            continue;
                        }
                        if (lector.NodeType != XmlNodeType.Element) continue;
                        if (!raiz) { if (lector.LocalName != "svg") return false; raiz = true; }
                        if (lector.LocalName == "defs") dentroDefs = true;
                        if (lector.NamespaceURI != NamespaceSvg || !ElementosSvg.Contains(lector.LocalName)) return false;
                        while (lector.MoveToNextAttribute())
                        {
                            if (lector.Name == "xmlns") { if (lector.Value != NamespaceSvg) return false; continue; }
                            if (lector.Prefix.Length != 0 || lector.NamespaceURI.Length != 0 || !AtributosSvg.Contains(lector.LocalName)) return false;
                            if (lector.LocalName == "id" && dentroDefs)
                            {
                                defsIds.Add(lector.Value.Trim());
                            }
                            string valor = lector.Value.ToLowerInvariant();
                            if (valor.Contains("url("))
                            {
                                var match = Regex.Match(valor, @"^url\(#([a-za-z0-9_\-]+)\)$", RegexOptions.IgnoreCase);
                                if (!match.Success) return false;
                                urlRefs.Add(match.Groups[1].Value);
                            }
                            if (new[] { "javascript:", "vbscript:", "data:", "http:", "https:", "file:", "@import", "expression", "\\", "/*", "*/" }.Any(valor.Contains)) return false;
                        }
                        lector.MoveToElement();
                    }
                    if (!raiz) return false;
                    if (urlRefs.Any(r => !defsIds.Contains(r))) return false;
                    return true;
                }
            }
            catch (XmlException) { return false; }
            catch (ArgumentException) { return false; }
        }

        private static EfactEvidenciaResultado Rechazar(string mensaje)
        {
            return new EfactEvidenciaResultado { Mensaje = mensaje };
        }
    }
}
