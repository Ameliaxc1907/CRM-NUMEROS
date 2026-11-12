$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $docPath = 'c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx'
    $pdfPath = 'c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027_test.pdf'
    $readOnly = $true
    $doc = $word.Documents.Open($docPath, [System.Type]::Missing, [ref]$readOnly)
    Write-Output "Pages: $($doc.ComputeStatistics([Microsoft.Office.Interop.Word.WdStatistic]::wdStatisticPages))"
    $doc.SaveAs([ref]$pdfPath, [ref]17) # 17 = wdFormatPDF
    $doc.Close([ref]$false)
    Write-Output "Saved to PDF! Length: $((Get-Item $pdfPath).Length)"
} catch {
    Write-Output "Error: $($_.Exception.Message)"
} finally {
    $word.Quit()
}
