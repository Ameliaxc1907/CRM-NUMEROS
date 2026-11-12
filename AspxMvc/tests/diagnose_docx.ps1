Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$docxPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($docxPath)

Write-Host "=== ENTRIES IN SOLICITUD DOCX ==="
foreach ($e in $zip.Entries) {
    Write-Host "$($e.FullName) ($($e.Length) bytes)"
}

function Show-EntryXml($entryName) {
    $entry = $zip.GetEntry($entryName)
    if ($entry) {
        Write-Host "`n=== $entryName ==="
        $sr = New-Object System.IO.StreamReader($entry.Open())
        $content = $sr.ReadToEnd()
        $sr.Close()
        if ($content.Length -gt 2000) {
            Write-Host $content.Substring(0, 2000)
            Write-Host "... [TRUNCATED, Total length: $($content.Length)]"
        } else {
            Write-Host $content
        }
    } else {
        Write-Host "`n=== $entryName NOT FOUND ==="
    }
}

Show-EntryXml "word/settings.xml"
Show-EntryXml "word/webSettings.xml"
Show-EntryXml "word/_rels/document.xml.rels"

$zip.Dispose()
