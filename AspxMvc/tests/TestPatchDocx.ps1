Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$sourceDoc = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$targetDoc = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027_patched.docx"

Copy-Item -Path $sourceDoc -Destination $targetDoc -Force

$zip = [System.IO.Compression.ZipFile]::Open($targetDoc, [System.IO.Compression.ZipArchiveMode]::Update)

# 1. Update document.xml
$entryDoc = $zip.GetEntry("word/document.xml")
$reader = New-Object System.IO.StreamReader($entryDoc.Open())
$docXml = $reader.ReadToEnd()
$reader.Close()
$entryDoc.Delete()

# Replace hardcoded dark colors with auto
$docXml = $docXml -replace 'w:color\s+w:val="(?:000000|231F20|211E1F)"', 'w:color w:val="auto"'

$newEntryDoc = $zip.CreateEntry("word/document.xml", [System.IO.Compression.CompressionLevel]::Optimal)
$writer = New-Object System.IO.StreamWriter($newEntryDoc.Open(), [System.Text.Encoding]::UTF8)
$writer.Write($docXml)
$writer.Flush()
$writer.Close()

# 2. Update settings.xml
$entrySettings = $zip.GetEntry("word/settings.xml")
if ($entrySettings) {
    $readerS = New-Object System.IO.StreamReader($entrySettings.Open())
    $settingsXml = $readerS.ReadToEnd()
    $readerS.Close()
    $entrySettings.Delete()

    # Set compatibilityMode to 15
    $settingsXml = $settingsXml -replace 'w:compatSetting\s+w:name="compatibilityMode"[^>]*w:val="\d+"', 'w:compatSetting w:name="compatibilityMode" w:uri="http://schemas.microsoft.com/office/word" w:val="15"'
    
    # Ensure w:view print
    if ($settingsXml -notmatch '<w:view') {
        $settingsXml = $settingsXml -replace '<w:settings([^>]*)>', '<w:settings$1><w:view w:val="print"/>'
    }

    $newEntryS = $zip.CreateEntry("word/settings.xml", [System.IO.Compression.CompressionLevel]::Optimal)
    $writerS = New-Object System.IO.StreamWriter($newEntryS.Open(), [System.Text.Encoding]::UTF8)
    $writerS.Write($settingsXml)
    $writerS.Flush()
    $writerS.Close()
}

$zip.Dispose()
Write-Output "Patched successfully!"

$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $readOnly = $true
    $doc = $word.Documents.Open($targetDoc, [System.Type]::Missing, [ref]$readOnly)
    Write-Output "Word opened patched docx successfully!"
    Write-Output "Paragraphs: $($doc.Paragraphs.Count)"
    Write-Output "Compatibility: $($doc.CompatibilityMode)"
    $doc.Close([ref]$false)
} finally {
    $word.Quit()
}
