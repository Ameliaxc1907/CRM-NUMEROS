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

$paras = $x.SelectNodes("//w:p", $nsMgr)
Write-Output "Total paragraphs: $($paras.Count)"
for ($i = 0; $i -lt [Math]::Min(10, $paras.Count); $i++) {
    Write-Output "=== PARA $i ==="
    Write-Output "Inner XML: $($paras[$i].InnerXml)"
    Write-Output "Inner Text: $($paras[$i].InnerText)"
}
