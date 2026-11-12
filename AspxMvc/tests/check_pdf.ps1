Add-Type -AssemblyName System.IO.Compression

# Check text in test_export.pdf
$bytes = [System.IO.File]::ReadAllBytes("c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\test_export.pdf")
$pdfText = [System.Text.Encoding]::ASCII.GetString($bytes)

Write-Host "PDF Size: $($bytes.Length)"
if ($pdfText -match "TEST_ARRASTRE_IVA_PN_VALIDA") {
    Write-Host "FOUND 'TEST_ARRASTRE_IVA_PN_VALIDA' in PDF!"
} else {
    Write-Host "NOT found plain text in PDF (might be compressed streams)"
}
