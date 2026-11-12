using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace AspxMvc.Tests
{
    public class InspectCartaCdRawXml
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

                    var para = xdoc.Descendants(w + "p").FirstOrDefault(x => x.Value.Contains("HOLGUIN"));
                    if (para != null)
                    {
                        Console.WriteLine(para.ToString());
                    }
                }
            }
        }
    }
}
