using System;
using System.IO;
using System.Xml;
using System.Xml.Linq;

namespace AspxMvc.Clases
{
    /// <summary>
    /// Utilidad compartida de lectura XML segura (sin DTD ni resolución de entidades externas).
    /// </summary>
    internal static class XmlLecturaSegura
    {
        private static XmlReaderSettings CrearConfiguracionSegura()
        {
            return new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null,
                MaxCharactersFromEntities = 1024
            };
        }

        internal static XDocument CargarXDocumentSeguro(string xml)
        {
            if (xml == null)
                throw new ArgumentNullException(nameof(xml));

            using (var sr = new StringReader(xml))
            using (var reader = XmlReader.Create(sr, CrearConfiguracionSegura()))
            {
                return XDocument.Load(reader, LoadOptions.None);
            }
        }

        internal static XDocument CargarXDocumentDesdeArchivoSeguro(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("La ruta del archivo XML es requerida.", nameof(path));

            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = XmlReader.Create(fs, CrearConfiguracionSegura()))
            {
                return XDocument.Load(reader, LoadOptions.None);
            }
        }
    }
}
