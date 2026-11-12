Add-Type -AssemblyName System.IO.Compression.FileSystem

$doc1 = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$doc2 = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\test_converted_modern.docx"

$zip1 = [System.IO.Compression.ZipFile]::OpenRead($doc1)
$zip2 = [System.IO.Compression.ZipFile]::OpenRead($doc2)

$s1 = (New-Object System.IO.StreamReader($zip1.GetEntry("word/settings.xml").Open())).ReadToEnd()
$s2 = (New-Object System.IO.StreamReader($zip2.GetEntry("word/settings.xml").Open())).ReadToEnd()

Write-Host "=== SETTINGS IN DOC1 ==="
Write-Host $s1

Write-Host "`n=== SETTINGS IN DOC2 ==="
Write-Host $s2

$zip1.Dispose()
$zip2.Dispose()
