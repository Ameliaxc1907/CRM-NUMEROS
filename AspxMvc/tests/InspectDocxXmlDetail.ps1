Add-Type -AssemblyName System.IO.Compression.FileSystem

$filePath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($filePath)
$entry = $zip.GetEntry("word/document.xml")
$stream = $entry.Open()
$reader = New-Object System.IO.StreamReader($stream)
$xml = $reader.ReadToEnd()
$reader.Close()
$zip.Dispose()

[xml]$x = $xml
$nsMgr = New-Object System.Xml.XmlNamespaceManager($x.NameTable)
$nsMgr.AddNamespace("w", "http://schemas.openxmlformats.org/wordprocessingml/2006/main")

$nodes = $x.SelectNodes("//w:t", $nsMgr)
Write-Output "Total w:t nodes: $($nodes.Count)"
$texts = @()
for ($i = 0; $i -lt [Math]::Min(25, $nodes.Count); $i++) {
    $texts += $nodes[$i].InnerText
}
Write-Output "Sample texts:"
Write-Output ($texts -join " | ")

# Let's check sections and body
$sectPr = $x.SelectNodes("//w:sectPr", $nsMgr)
Write-Output "SectPr count: $($sectPr.Count)"
foreach ($sp in $sectPr) {
    Write-Output "SectPr OuterXml: $($sp.OuterXml)"
}
