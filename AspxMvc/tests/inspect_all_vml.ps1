Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$docxPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($docxPath)
$entry = $zip.GetEntry("word/document.xml")
$sr = New-Object System.IO.StreamReader($entry.Open())
$xml = $sr.ReadToEnd()
$sr.Close()
$zip.Dispose()

[xml]$x = $xml
$nsMgr = New-Object System.Xml.XmlNamespaceManager($x.NameTable)
$nsMgr.AddNamespace("w", "http://schemas.openxmlformats.org/wordprocessingml/2006/main")
$nsMgr.AddNamespace("v", "urn:schemas-microsoft-com:vml")

Write-Host "=== VML Nodes ==="
$vml = $x.SelectNodes("//v:*", $nsMgr)
Write-Host "Total VML nodes: $($vml.Count)"
foreach ($node in $vml) {
    $fill = $node.GetAttribute("fillcolor")
    $id = $node.GetAttribute("id")
    $style = $node.GetAttribute("style")
    Write-Host "Node: $($node.LocalName) | id: $id | fillcolor: $fill | style: $style"
}

Write-Host "`n=== w:shd Nodes ==="
$shds = $x.SelectNodes("//w:shd", $nsMgr)
Write-Host "Total w:shd nodes: $($shds.Count)"
foreach ($s in $shds) {
    Write-Host "shd: fill=$($s.GetAttribute('w:fill')) val=$($s.GetAttribute('w:val')) color=$($s.GetAttribute('w:color'))"
}
