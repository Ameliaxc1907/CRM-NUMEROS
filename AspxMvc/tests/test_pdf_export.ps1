$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $docPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
    $doc = $word.Documents.Open($docPath, [ref]$false, [ref]$true)
    
    $pdfPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\test_export.pdf"
    $doc.ExportAsFixedFormat($pdfPath, [Microsoft.Office.Interop.Word.WdExportFormat]::wdExportFormatPDF)
    Write-Host "Exported to PDF successfully. File size: $((Get-Item $pdfPath).Length) bytes"
    
    $doc.Close([ref]$false)
} finally {
    $word.Quit()
}
