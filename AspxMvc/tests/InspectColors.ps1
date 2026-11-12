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

$colors = $x.SelectNodes("//w:color", $nsMgr)
Write-Output "Color tags count: $($colors.Count)"
$colorVals = @{}
foreach ($c in $colors) {
    $v = $c.GetAttribute("w:val")
    $colorVals[$v] = [int]$colorVals[$v] + 1
}
foreach ($k in $colorVals.Keys) {
    Write-Output "Color $k : $($colorVals[$k])"
}

$shd = $x.SelectNodes("//w:shd", $nsMgr)
Write-Output "Shd tags count: $($shd.Count)"
$shdVals = @{}
foreach ($s in $shd) {
    $v = $s.GetAttribute("w:fill")
    $shdVals[$v] = [int]$shdVals[$v] + 1
}
foreach ($k in $shdVals.Keys) {
    Write-Output "Shd fill $k : $($shdVals[$k])"
}

# Check styles.xml
$zip2 = [System.IO.Compression.ZipFile]::OpenRead($filePath)
$sEntry = $zip2.GetEntry("word/styles.xml")
$ss = $sEntry.Open()
$sr = New-Object System.IO.StreamReader($ss)
$sXml = $sr.ReadToEnd()
$sr.Close()
$zip2.Dispose()

[xml]$sx = $sXml
$sColors = $sx.SelectNodes("//w:color", $nsMgr)
Write-Output "Styles color tags count: $($sColors.Count)"
$sColorVals = @{}
foreach ($sc in $sColors) {
    $v = $sc.GetAttribute("w:val")
    $sColorVals[$v] = [int]$sColorVals[$v] + 1
}
foreach ($k in $sColorVals.Keys) {
    Write-Output "Style Color $k : $($sColorVals[$k])"
}
