Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $cleanDocPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\tests\clean_modern_word.docx"
    $doc = $word.Documents.Add()
    $doc.Content.Text = "Prueba de documento limpio"
    $doc.SaveAs([ref]$cleanDocPath, [ref]16)
    $doc.Close([ref]$false)
} finally {
    $word.Quit()
}

Write-Output "Clean modern document created: $cleanDocPath"

# Compare zip parts
$doc1 = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$doc2 = "c:\Users\ameli\source\repos\CRM\AspxMvc\tests\clean_modern_word.docx"

$zip1 = [System.IO.Compression.ZipFile]::OpenRead($doc1)
$zip2 = [System.IO.Compression.ZipFile]::OpenRead($doc2)

Write-Output "`n=== PARTS IN SOLICITUD 1027 ==="
foreach ($e in $zip1.Entries) { Write-Output $e.FullName }

Write-Output "`n=== PARTS IN CLEAN MODERN WORD ==="
foreach ($e in $zip2.Entries) { Write-Output $e.FullName }

$zip1.Dispose()
$zip2.Dispose()
