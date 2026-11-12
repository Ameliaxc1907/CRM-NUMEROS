Add-Type -AssemblyName System.IO.Compression.FileSystem

$doc1 = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$doc2 = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\test_converted_modern.docx"

$zip1 = [System.IO.Compression.ZipFile]::OpenRead($doc1)
$zip2 = [System.IO.Compression.ZipFile]::OpenRead($doc2)

Write-Host "=== PARTS IN DOC1 ==="
foreach ($e in $zip1.Entries) { Write-Host $e.FullName }

Write-Host "`n=== PARTS IN DOC2 (test_converted_modern) ==="
foreach ($e in $zip2.Entries) { Write-Host $e.FullName }

$zip1.Dispose()
$zip2.Dispose()
