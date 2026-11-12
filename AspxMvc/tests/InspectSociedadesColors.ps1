Add-Type -AssemblyName System.IO.Compression.FileSystem

$filePath = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx"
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

$runs = $x.SelectNodes("//w:r[.//w:color]", $nsMgr)
Write-Output "Sociedades runs with color: $($runs.Count)"
foreach ($run in $runs) {
    $c = $run.SelectSingleNode(".//w:color", $nsMgr).GetAttribute("w:val")
    $t = $run.InnerText
    if (![string]::IsNullOrWhiteSpace($t)) {
        Write-Output "Color ${c}: ${t}"
    }
}
