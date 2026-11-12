Add-Type -AssemblyName System.IO.Compression.FileSystem

$filePath = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Solicitud_Devolucion_SRI_PN_No_Obligados.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($filePath)
$entry = $zip.GetEntry("word/styles.xml")
$s = $entry.Open()
$r = New-Object System.IO.StreamReader($s)
$xml = $r.ReadToEnd()
$r.Close()
$zip.Dispose()

[xml]$x = $xml
$nsMgr = New-Object System.Xml.XmlNamespaceManager($x.NameTable)
$nsMgr.AddNamespace("w", "http://schemas.openxmlformats.org/wordprocessingml/2006/main")

$def = $x.SelectSingleNode("//w:docDefaults", $nsMgr)
if ($def) {
    Write-Output "docDefaults: $($def.OuterXml)"
}

$normal = $x.SelectSingleNode("//w:style[@w:default='1' and @w:type='paragraph']", $nsMgr)
if ($normal) {
    Write-Output "Normal style: $($normal.OuterXml)"
}
