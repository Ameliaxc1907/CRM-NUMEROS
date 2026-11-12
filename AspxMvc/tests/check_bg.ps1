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

$bg = $x.SelectNodes("//w:background", $nsMgr)
Write-Host "w:background count: $($bg.Count)"
foreach ($b in $bg) {
    Write-Host "OuterXml: $($b.OuterXml)"
}

$displayBg = $x.SelectNodes("//w:displayBackgroundShape", $nsMgr)
Write-Host "displayBackgroundShape count: $($displayBg.Count)"
foreach ($d in $displayBg) {
    Write-Host "OuterXml: $($d.OuterXml)"
}
