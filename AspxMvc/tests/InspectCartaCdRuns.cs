using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace AspxMvc.Tests
{
    public class InspectCartaCdRuns
    {
        public static void Main()
        {
            string p = @"baseFormato\Plantilla_Carta_CD_SRI.docx";
            using (var zip = ZipFile.OpenRead(p))
            {
                var entry = zip.GetEntry("word/document.xml");
                using (var reader = new StreamReader(entry.Open()))
                {
                    XDocument xdoc = XDocument.Parse(reader.ReadToEnd());
                    XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

                    foreach (var para in xdoc.Descendants(w + "p"))
                    {
                        string text = string.Concat(para.Descendants(w + "t").Select(x => x.Value));
                        if (text.Contains("HOLGUIN") || text.Contains("SEHOLME") || text.Contains("Cantidad de documentos") || text.Contains("Firma"))
                        {
                            Console.WriteLine("\n--- Para: " + text);
                            foreach (var r in para.Descendants(w + "r"))
                            {
                                string rt = string.Concat(r.Descendants(w + "t").Select(x => x.Value));
                                Console.WriteLine("  run: [" + rt + "]");
                            }
                        }
                    }
                }
            }
        }
    }
}
