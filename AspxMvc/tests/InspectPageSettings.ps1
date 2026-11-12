Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$f = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($f)
$entry = $zip.GetEntry("word/document.xml")
$xml = (New-Object System.IO.StreamReader($entry.Open())).ReadToEnd()

[xml]$x = $xml
$nsMgr = New-Object System.Xml.XmlNamespaceManager($x.NameTable)
$nsMgr.AddNamespace("w", "http://schemas.openxmlformats.org/wordprocessingml/2006/main")

$sectPr = $x.SelectNodes("//w:sectPr", $nsMgr)
Write-Output "sectPr count: $($sectPr.Count)"
foreach ($s in $sectPr) {
    Write-Output "OuterXml: $($s.OuterXml)"
}

$body = $x.SelectSingleNode("//w:body", $nsMgr)
Write-Output "Body child nodes count: $($body.ChildNodes.Count)"
$types = @{}
foreach ($node in $body.ChildNodes) {
    $name = $node.LocalName
    $types[$name] = [int]$types[$name] + 1
}
foreach ($k in $types.Keys) {
    Write-Output "Child $k : $($types[$k])"
}

$zip.Dispose()
