Add-Type -AssemblyName System.IO.Compression.FileSystem

$docx = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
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
foreach ($p in $picts) {
    # Find enclosing paragraph
    $parent = $p.ParentNode
    while ($parent -ne $null -and $parent.LocalName -ne "p") {
        $parent = $parent.ParentNode
    }
    Write-Host "Pict child of $($p.ParentNode.Name), inside paragraph: $($parent.GetAttribute('w14:paraId'))"
    $shape = $p.SelectSingleNode(".//v:*", $nsMgr)
    Write-Host "Shape id: $($shape.GetAttribute('id')) | style: $($shape.GetAttribute('style'))"
}
