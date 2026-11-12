Add-Type -AssemblyName System.IO.Compression.FileSystem

$docx = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\test_converted_modern.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($docx)
$entry = $zip.GetEntry("word/document.xml")
$reader = New-Object System.IO.StreamReader($entry.Open())
$xml = $reader.ReadToEnd()
$reader.Close()
$zip.Dispose()

[xml]$x = $xml
$nsMgr = New-Object System.Xml.XmlNamespaceManager($x.NameTable)
$nsMgr.AddNamespace("w", "http://schemas.openxmlformats.org/wordprocessingml/2006/main")

$paras = $x.SelectNodes("//w:p", $nsMgr)
Write-Host "Paragraphs count: $($paras.Count)"
for ($i = 0; $i -lt [Math]::Min(15, $paras.Count); $i++) {
    Write-Host "P ${i}: '$($paras[$i].InnerText)'"
}
