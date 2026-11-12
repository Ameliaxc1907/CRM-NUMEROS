using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

class Program
{
    static void Main()
    {
        byte[] bytes = File.ReadAllBytes(@"C:\Users\ameli\.gemini\antigravity\brain\4f6b6127-9b0a-4926-8ae1-e2cc8f2970ce\.user_uploaded\media_1794506733937_318b5517.pdf");
        string text = Encoding.ASCII.GetString(bytes);

        var matches = Regex.Matches(text, @"/Type/Font\b.*?/BaseFont/([^\s/>]+)");
        foreach (Match m in matches)
        {
            Console.WriteLine(m.Value);
        }
    }
}
