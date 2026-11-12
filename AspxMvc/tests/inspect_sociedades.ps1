Add-Type -AssemblyName System.IO.Compression.FileSystem

$docx = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx"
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

$picts = $x.SelectNodes("//w:pict", $nsMgr)
Write-Host "Sociedades w:pict count: $($picts.Count)"
foreach ($p in $picts) {
    $s = $p.SelectSingleNode(".//v:*", $nsMgr)
    Write-Host "Shape: $($s.GetAttribute('id'))"
}
