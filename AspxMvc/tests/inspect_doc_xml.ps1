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
$nsMgr.AddNamespace("v", "urn:schemas-microsoft-com:vml")
$nsMgr.AddNamespace("w10", "urn:schemas-microsoft-com:office:word")
$nsMgr.AddNamespace("wp", "http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing")
$nsMgr.AddNamespace("a", "http://schemas.openxmlformats.org/drawingml/2006/main")

Write-Host "=== Shapes and Pict in document.xml ==="
$picts = $x.SelectNodes("//w:pict", $nsMgr)
Write-Host "Total w:pict count: $($picts.Count)"
foreach ($p in $picts) {
    Write-Host "--- PICT: Parent is $($p.ParentNode.Name)"
    $s = $p.OuterXml
    if ($s.Length -gt 500) { $s = $s.Substring(0, 500) + "..." }
    Write-Host $s
}

$drawings = $x.SelectNodes("//w:drawing", $nsMgr)
Write-Host "Total w:drawing count: $($drawings.Count)"

Write-Host "`n=== First 5 paragraphs text ==="
$paras = $x.SelectNodes("//w:p", $nsMgr)
for ($i = 0; $i -lt [Math]::Min(10, $paras.Count); $i++) {
    Write-Host "P $i : '$($paras[$i].InnerText)' (Parent: $($paras[$i].ParentNode.Name))"
}
