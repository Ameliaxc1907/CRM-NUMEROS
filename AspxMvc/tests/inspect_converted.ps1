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
$nsMgr.AddNamespace("v", "urn:schemas-microsoft-com:vml")
$nsMgr.AddNamespace("wp", "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing")

$picts = $x.SelectNodes("//w:pict", $nsMgr)
Write-Host "w:pict in converted: $($picts.Count)"

$drawings = $x.SelectNodes("//w:drawing", $nsMgr)
Write-Host "w:drawing in converted: $($drawings.Count)"
foreach ($d in $drawings) {
    Write-Host "Drawing parent: $($d.ParentNode.Name)"
}
