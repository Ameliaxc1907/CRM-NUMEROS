using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace AspxMvc.Tests
{
    public class InspectCartaCd
    {
        public static void Main()
        {
            string p = @"baseFormato\Plantilla_Carta_CD_SRI.docx";
            Console.WriteLine("Exists: " + File.Exists(p));
            if (!File.Exists(p)) return;

            using (var zip = ZipFile.OpenRead(p))
            {
                var entry = zip.GetEntry("word/document.xml");
                if (entry == null) { Console.WriteLine("No document.xml"); return; }
                using (var reader = new StreamReader(entry.Open()))
                {
                    string xml = reader.ReadToEnd();
                    Console.WriteLine("Length: " + xml.Length);
                    XDocument xdoc = XDocument.Parse(xml);
                    XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";
                    int i = 0;
                    foreach (var para in xdoc.Descendants(w + "p"))
                    {
                        string t = string.Concat(para.Descendants(w + "t").Select(x => x.Value));
                        if (!string.IsNullOrWhiteSpace(t))
                            Console.WriteLine(string.Format("[P{0}] {1}", ++i, t));
                    }
                }
            }
        }
    }
}
