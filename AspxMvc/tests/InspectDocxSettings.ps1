Add-Type -AssemblyName System.IO.Compression.FileSystem

$filePath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($filePath)
foreach ($entry in $zip.Entries) {
    Write-Output "Entry: $($entry.FullName), Compressed: $($entry.CompressedLength), Size: $($entry.Length)"
}

$settingsEntry = $zip.GetEntry("word/settings.xml")
if ($settingsEntry -ne $null) {
    $s = $settingsEntry.Open()
    $r = New-Object System.IO.StreamReader($s)
    $xml = $r.ReadToEnd()
    $r.Close()
    Write-Output "`n--- word/settings.xml ---`n$xml"
}

$zip.Dispose()
