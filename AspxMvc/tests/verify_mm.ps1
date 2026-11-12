Add-Type -AssemblyName System.IO.Compression.FileSystem

$f = "Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Carta_Responsabilidad_CD_Orden_1027.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($f)
$s = (New-Object System.IO.StreamReader($zip.GetEntry('word/settings.xml').Open())).ReadToEnd()
Write-Host "Carta has mailMerge: " ($s -match 'mailMerge')
Write-Host "Carta has recipientData entry: " ($zip.GetEntry('word/recipientData.xml') -ne $null)
$zip.Dispose()
