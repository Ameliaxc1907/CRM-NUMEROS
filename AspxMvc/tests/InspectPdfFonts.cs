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

        // Find font definitions and text operators
        var lines = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var line in lines)
        {
            if (line.Contains("/F") || line.Contains("Tf") || line.Contains("Tm") || line.Contains("Td") || line.Contains("Tj") || line.Contains("TJ"))
            {
                Console.WriteLine(line);
            }
        }
    }
}
