using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

class Program
{
    static void Main()
    {
        byte[] bytes = File.ReadAllBytes(@"c:\Users\ameli\source\repos\CRM\AspxMvc\tests\decompressed_ref_pdf.txt");
        string text = Encoding.GetEncoding(1252).GetString(bytes);

        // Find all text showings Tj or TJ
        var matches = Regex.Matches(text, @"\((.*?)\)\s*Tj|\[(.*?)\]\s*TJ");
        Console.WriteLine("Total text tokens: " + matches.Count);
        foreach (Match m in matches)
        {
            Console.WriteLine(m.Value);
        }
    }
}
