Add-Type -AssemblyName System.IO.Compression.FileSystem

$filePath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($filePath)
$entry = $zip.GetEntry("word/document.xml")
$s = $entry.Open()
$r = New-Object System.IO.StreamReader($s)
$xml = $r.ReadToEnd()
$r.Close()
$zip.Dispose()

[xml]$x = $xml
$nsMgr = New-Object System.Xml.XmlNamespaceManager($x.NameTable)
$nsMgr.AddNamespace("w", "http://schemas.openxmlformats.org/wordprocessingml/2006/main")
$nsMgr.AddNamespace("v", "urn:schemas-microsoft-com:vml")

$picts = $x.SelectNodes("//w:pict", $nsMgr)
Write-Output "Picts count: $($picts.Count)"
foreach ($p in $picts) {
    Write-Output "Pict parent: $($p.ParentNode.Name)"
    $shapes = $p.SelectNodes(".//v:*", $nsMgr)
    foreach ($sh in $shapes) {
        Write-Output "  VML Shape: $($sh.Name), id: $($sh.GetAttribute('id')), style: $($sh.GetAttribute('style'))"
    }
}
