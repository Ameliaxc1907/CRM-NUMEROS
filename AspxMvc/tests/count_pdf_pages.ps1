$bytes = [System.IO.File]::ReadAllBytes("c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\test_export.pdf")
$pdfStr = [System.Text.Encoding]::ASCII.GetString($bytes)

# Count /Type /Page
$pageMatches = [regex]::Matches($pdfStr, "/Type\s*/Page[^s]")
Write-Host "Total /Type /Page count in PDF: $($pageMatches.Count)"
