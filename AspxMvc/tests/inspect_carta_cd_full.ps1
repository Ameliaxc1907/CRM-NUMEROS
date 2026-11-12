Add-Type -AssemblyName System.IO.Compression.FileSystem

$cdPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Carta_Responsabilidad_CD_Orden_1027.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($cdPath)

Write-Host "=== ENTRIES IN CARTA CD ==="
foreach ($e in $zip.Entries) {
    Write-Host "$($e.FullName) ($($e.Length) bytes)"
}

$entryDoc = $zip.GetEntry("word/document.xml")
if ($entryDoc) {
    $sr = New-Object System.IO.StreamReader($entryDoc.Open())
    $docXml = $sr.ReadToEnd()
    $sr.Close()
    
    [xml]$x = $docXml
    $nsMgr = New-Object System.Xml.XmlNamespaceManager($x.NameTable)
    $nsMgr.AddNamespace("w", "http://schemas.openxmlformats.org/wordprocessingml/2006/main")
    
    $paras = $x.SelectNodes("//w:p", $nsMgr)
    Write-Host "Paragraphs count: $($paras.Count)"
    for ($i = 0; $i -lt [Math]::Min(10, $paras.Count); $i++) {
        Write-Host "P ${i}: '$($paras[$i].InnerText)'"
    }
}

$entrySettings = $zip.GetEntry("word/settings.xml")
if ($entrySettings) {
    $sr = New-Object System.IO.StreamReader($entrySettings.Open())
    Write-Host "`n=== settings.xml ==="
    Write-Host $sr.ReadToEnd()
    $sr.Close()
}

$zip.Dispose()
