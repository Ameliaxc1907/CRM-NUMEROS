try {
    $word = New-Object -ComObject Word.Application
    $word.Visible = $false
    Write-Host "Word COM object created successfully. Version: $($word.Version)"
    
    $docPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
    $doc = $word.Documents.Open($docPath, [ref]$false, [ref]$true) # Open ReadOnly
    
    Write-Host "Document opened: $($doc.Name)"
    Write-Host "Pages count: $($doc.ComputeStatistics([Microsoft.Office.Interop.Word.WdStatistic]::wdStatisticPages))"
    Write-Host "Words count: $($doc.ComputeStatistics([Microsoft.Office.Interop.Word.WdStatistic]::wdStatisticWords))"
    Write-Host "Characters count: $($doc.ComputeStatistics([Microsoft.Office.Interop.Word.WdStatistic]::wdStatisticCharacters))"
    Write-Host "ActiveWindow View Type: $($word.ActiveWindow.View.Type)"
    Write-Host "ActiveWindow View Zoom Percentage: $($word.ActiveWindow.View.Zoom.Percentage)"
    
    $doc.Close([ref]$false)
    $word.Quit()
} catch {
    Write-Host "Error: $_"
    if ($word) { $word.Quit() }
}
