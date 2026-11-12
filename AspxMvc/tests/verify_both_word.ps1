$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    # 1. Solicitud 1027
    $solPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
    $doc1 = $word.Documents.Open($solPath, [ref]$false, [ref]$true)
    Write-Host "DOC1 Solicitud: $($doc1.Name) | Words=$($doc1.ComputeStatistics([Microsoft.Office.Interop.Word.WdStatistic]::wdStatisticWords)) | Compat=$($doc1.CompatibilityMode)"
    $pdf1 = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\verify_solicitud.pdf"
    $doc1.ExportAsFixedFormat($pdf1, [Microsoft.Office.Interop.Word.WdExportFormat]::wdExportFormatPDF)
    Write-Host "DOC1 Exported PDF: $((Get-Item $pdf1).Length) bytes"
    $doc1.Close([ref]$false)

    # 2. Carta CD 1027
    $cdPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Carta_Responsabilidad_CD_Orden_1027.docx"
    $doc2 = $word.Documents.Open($cdPath, [ref]$false, [ref]$true)
    Write-Host "DOC2 Carta CD: $($doc2.Name) | Words=$($doc2.ComputeStatistics([Microsoft.Office.Interop.Word.WdStatistic]::wdStatisticWords)) | Compat=$($doc2.CompatibilityMode)"
    $pdf2 = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\verify_carta.pdf"
    $doc2.ExportAsFixedFormat($pdf2, [Microsoft.Office.Interop.Word.WdExportFormat]::wdExportFormatPDF)
    Write-Host "DOC2 Exported PDF: $((Get-Item $pdf2).Length) bytes"
    $doc2.Close([ref]$false)

    Write-Host "AMBOS DOCUMENTOS VERIFICADOS CON WORD COM EXITOSAMENTE!"
} finally {
    $word.Quit()
}
