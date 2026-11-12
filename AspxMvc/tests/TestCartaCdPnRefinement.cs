using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using AspxMvc.GestionTributaria;

namespace AspxMvc.Tests
{
    public class TestCartaCdPnRefinement
    {
        public static void Main()
        {
            string p = @"baseFormato\Plantilla_Carta_CD_SRI.docx";
            byte[] tplBytes = File.ReadAllBytes(p);

            string nombre = "CARLOS ANDRES MENDOZA LOOR";
            string cedula = "0999999003";
            string ruc = "0999999003001";
            string ciudad = "Guayaquil";

            var fieldValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "NOMBRE", nombre },
                { "CEDULA", cedula },
                { "EMPRESA", nombre },
                { "RUC", ruc },
                { "CANTIDAD", "5" }
            };

            using (var ms = new MemoryStream())
            {
                ms.Write(tplBytes, 0, tplBytes.Length);
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Update, true))
                {
                    var entry = zip.GetEntry("word/document.xml");
                    XDocument xdoc;
                    using (var reader = new StreamReader(entry.Open()))
                    {
                        xdoc = XDocument.Parse(reader.ReadToEnd());
                    }

                    XNamespace w = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

                    // Reemplazo en P5
                    foreach (var para in xdoc.Descendants(w + "p"))
                    {
                        string pVal = para.Value;
                        if (pVal.Contains("HOLGUIN") || pVal.Contains("De conformidad"))
                        {
                            foreach (var r in para.Elements(w + "r"))
                            {
                                var t = r.Element(w + "t");
                                if (t != null)
                                {
                                    if (t.Value.Trim() == "Quito") t.Value = ciudad;
                                    if (t.Value.Contains("en calidad de representante legal de"))
                                    {
                                        t.Value = "por mis propios derechos, ";
                                    }
                                }
                            }
                        }
                        else if (pVal.Contains("Representante legal de"))
                        {
                            foreach (var r in para.Elements(w + "r"))
                            {
                                var t = r.Element(w + "t");
                                if (t != null && t.Value.Contains("Representante legal de"))
                                {
                                    t.Value = "Contribuyente: ";
                                }
                            }
                        }
                    }

                    // Process merges with EMPRESA = "" for P5 if needed, or check what happens
                    // Let's see what the paragraph text becomes
                    foreach (var para in xdoc.Descendants(w + "p"))
                    {
                        string t = string.Concat(para.Descendants(w + "t").Select(x => x.Value));
                        if (t.Contains("CARLOS") || t.Contains("De conformidad") || t.Contains("Contribuyente") || t.Contains("Representante"))
                        {
                            Console.WriteLine("PARA: " + t);
                        }
                    }
                }
            }
        }
    }
}
