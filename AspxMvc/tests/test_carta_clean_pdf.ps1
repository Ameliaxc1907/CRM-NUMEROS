$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $docPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Carta_Clean.docx"
    $doc = $word.Documents.Open($docPath)
    
    $pdfPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\carta_clean.pdf"
    $doc.ExportAsFixedFormat($pdfPath, [Microsoft.Office.Interop.Word.WdExportFormat]::wdExportFormatPDF)
    Write-Host "Carta clean exported to PDF: $((Get-Item $pdfPath).Length) bytes"
    
    $doc.Close([ref]$false)
} finally {
    $word.Quit()
}
