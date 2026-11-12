Add-Type -AssemblyName System.IO.Compression.FileSystem

$filePath = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\test_converted_modern.docx"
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

$nodes = $x.SelectNodes("//w:t", $nsMgr)
$placeholders = @()
foreach ($n in $nodes) {
    if ($n.InnerText -match '\{\{[^\}]+\}\}') {
        $placeholders += $Matches[0]
    }
}
Write-Output "Placeholders found: $($placeholders.Count)"
Write-Output ($placeholders -join ", ")
