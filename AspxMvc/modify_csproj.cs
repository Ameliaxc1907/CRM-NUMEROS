using System;
using System.Xml;
using System.Text;

class Program
{
    static void Main()
    {
        string file = ""AspxMvc.csproj"";
        XmlDocument doc = new XmlDocument();
        doc.PreserveWhitespace = true;
        doc.Load(file);
        
        XmlNamespaceManager nsmgr = new XmlNamespaceManager(doc.NameTable);
        nsmgr.AddNamespace(""ns"", ""http://schemas.microsoft.com/developer/msbuild/2003"");
        
        // Find the ItemGroup that has Content elements (specifically Index.aspx)
        XmlNode contentNode = doc.SelectSingleNode(""//ns:Content[@Include='Index.aspx']"", nsmgr);
        if (contentNode != null)
        {
            // check if ServiciosCliente.aspx is already there
            if (doc.SelectSingleNode(""//ns:Content[@Include='Mantenimientos\\ServiciosCliente.aspx']"", nsmgr) == null)
            {
                XmlElement newContent = doc.CreateElement(""Content"", nsmgr.LookupNamespace(""ns""));
                newContent.SetAttribute(""Include"", ""Mantenimientos\\ServiciosCliente.aspx"");
                contentNode.ParentNode.InsertAfter(newContent, contentNode);
                contentNode.ParentNode.InsertAfter(doc.CreateTextNode(""\r\n    ""), contentNode);
            }
        }
        
        // Find Compile elements
        XmlNode compileNode = doc.SelectSingleNode(""//ns:Compile[@Include='Models\\MensajeViewModel.cs']"", nsmgr);
        if (compileNode != null)
        {
            if (doc.SelectSingleNode(""//ns:Compile[@Include='Mantenimientos\\ServiciosCliente.aspx.cs']"", nsmgr) == null)
            {
                XmlElement cs = doc.CreateElement(""Compile"", nsmgr.LookupNamespace(""ns""));
                cs.SetAttribute(""Include"", ""Mantenimientos\\ServiciosCliente.aspx.cs"");
                XmlElement dep1 = doc.CreateElement(""DependentUpon"", nsmgr.LookupNamespace(""ns""));
                dep1.InnerText = ""ServiciosCliente.aspx"";
                XmlElement sub = doc.CreateElement(""SubType"", nsmgr.LookupNamespace(""ns""));
                sub.InnerText = ""ASPXCodeBehind"";
                cs.AppendChild(doc.CreateTextNode(""\r\n      ""));
                cs.AppendChild(dep1);
                cs.AppendChild(doc.CreateTextNode(""\r\n      ""));
                cs.AppendChild(sub);
                cs.AppendChild(doc.CreateTextNode(""\r\n    ""));
                
                compileNode.ParentNode.InsertBefore(cs, compileNode);
                compileNode.ParentNode.InsertBefore(doc.CreateTextNode(""\r\n    ""), compileNode);
                
                XmlElement des = doc.CreateElement(""Compile"", nsmgr.LookupNamespace(""ns""));
                des.SetAttribute(""Include"", ""Mantenimientos\\ServiciosCliente.aspx.designer.cs"");
                XmlElement dep2 = doc.CreateElement(""DependentUpon"", nsmgr.LookupNamespace(""ns""));
                dep2.InnerText = ""ServiciosCliente.aspx"";
                des.AppendChild(doc.CreateTextNode(""\r\n      ""));
                des.AppendChild(dep2);
                des.AppendChild(doc.CreateTextNode(""\r\n    ""));
                
                compileNode.ParentNode.InsertBefore(des, compileNode);
                compileNode.ParentNode.InsertBefore(doc.CreateTextNode(""\r\n    ""), compileNode);
            }
        }
        
        using (XmlTextWriter writer = new XmlTextWriter(file, new UTF8Encoding(true)))
        {
            writer.Formatting = Formatting.None; // We preserved whitespace
            doc.Save(writer);
        }
        Console.WriteLine(""Done"");
    }
}
