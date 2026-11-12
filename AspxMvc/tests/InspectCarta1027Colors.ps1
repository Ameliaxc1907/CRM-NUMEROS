Add-Type -AssemblyName System.IO.Compression.FileSystem

$filePath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Carta_Responsabilidad_CD_Orden_1027.docx"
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

$colors = $x.SelectNodes("//w:color", $nsMgr)
Write-Output "Carta 1027 Color tags count: $($colors.Count)"
$colorVals = @{}
foreach ($c in $colors) {
    $v = $c.GetAttribute("w:val")
    $colorVals[$v] = [int]$colorVals[$v] + 1
}
foreach ($k in $colorVals.Keys) {
    Write-Output "Color $k : $($colorVals[$k])"
}
