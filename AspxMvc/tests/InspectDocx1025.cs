using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;

namespace AspxMvc.Tests
{
    public class InspectDocx1025
    {
        public static void Main()
        {
            string path = @"Documentos\OrdenesDevoluciones\1025\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1025.docx";
            Console.WriteLine("File path: " + path);
            Console.WriteLine("File exists: " + File.Exists(path));
            if (!File.Exists(path)) return;

            var fi = new FileInfo(path);
            Console.WriteLine("Length: " + fi.Length + " bytes");
            Console.WriteLine("CreationTime: " + fi.CreationTime);
            Console.WriteLine("LastWriteTime: " + fi.LastWriteTime);

            using (var zip = ZipFile.OpenRead(path))
            {
                Console.WriteLine("\nEntries count: " + zip.Entries.Count);
                foreach (var entry in zip.Entries)
                {
                    Console.WriteLine(string.Format(" - {0} ({1} bytes, compressed {2})", entry.FullName, entry.Length, entry.CompressedLength));
                }

                var docEntry = zip.GetEntry("word/document.xml");
                if (docEntry != null)
                {
                    using (var stream = docEntry.Open())
                    using (var reader = new StreamReader(stream))
                    {
                        string xml = reader.ReadToEnd();
                        Console.WriteLine("\n=== word/document.xml (length: " + xml.Length + ") ===");
                        XDocument xdoc = XDocument.Parse(xml);
                        XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

                        var paragraphs = xdoc.Descendants(w + "p").ToList();
                        Console.WriteLine("Total paragraphs: " + paragraphs.Count);
                        int pIdx = 0;
                        foreach (var p in paragraphs)
                        {
                            string text = string.Concat(p.Descendants(w + "t").Select(t => t.Value));
                            if (!string.IsNullOrWhiteSpace(text))
                            {
                                Console.WriteLine(string.Format("[P{0}] {1}", ++pIdx, text));
                            }
                        }

                        var tables = xdoc.Descendants(w + "tbl").ToList();
                        Console.WriteLine("\nTotal tables: " + tables.Count);
                        int tIdx = 0;
                        foreach (var tbl in tables)
                        {
                            Console.WriteLine(string.Format("\n--- Table {0} ---", ++tIdx));
                            foreach (var row in tbl.Descendants(w + "tr"))
                            {
                                var cells = row.Descendants(w + "tc").Select(c => string.Concat(c.Descendants(w + "t").Select(t => t.Value)).Trim()).ToList();
                                Console.WriteLine(" | " + string.Join(" | ", cells) + " |");
                            }
                        }
                    }
                }
                else
                {
                    Console.WriteLine("ERROR: word/document.xml not found in zip!");
                }
            }
        }
    }
}
