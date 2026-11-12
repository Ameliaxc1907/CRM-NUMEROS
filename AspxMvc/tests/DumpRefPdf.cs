using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

class Program
{
    static void Main()
    {
        string path = @"C:\Users\ameli\.gemini\antigravity\brain\4f6b6127-9b0a-4926-8ae1-e2cc8f2970ce\.user_uploaded\media_1794506733937_318b5517.pdf";
        byte[] bytes = File.ReadAllBytes(path);
        string text = Encoding.ASCII.GetString(bytes);

        Match m = Regex.Match(text, @"/Filter/FlateDecode/Length\s+(\d+).*?stream\r?\n", RegexOptions.Singleline);
        if (m.Success)
        {
            int len = int.Parse(m.Groups[1].Value);
            int start = m.Index + m.Length;
            Console.WriteLine("Found stream, len = " + len + ", start = " + start);

            using (var ms = new MemoryStream(bytes, start + 2, len - 2)) // Skip 2 zlib header bytes
            using (var ds = new DeflateStream(ms, CompressionMode.Decompress))
            using (var sr = new StreamReader(ds, Encoding.GetEncoding(1252)))
            {
                string decompressed = sr.ReadToEnd();
                Console.WriteLine("Decompressed length: " + decompressed.Length);
                File.WriteAllText(@"c:\Users\ameli\source\repos\CRM\AspxMvc\tests\decompressed_ref_pdf.txt", decompressed, Encoding.GetEncoding(1252));
                Console.WriteLine("Saved to tests/decompressed_ref_pdf.txt");
            }
        }
        else
        {
            Console.WriteLine("Match failed");
        }
    }
}
