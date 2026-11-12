$word = New-Object -ComObject Word.Application
$word.Visible = $true
try {
    $docPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
    $doc = $word.Documents.Open($docPath)
    
    Write-Host "Zoom: $($word.ActiveWindow.View.Zoom.Percentage)%"
    Write-Host "View Type: $($word.ActiveWindow.View.Type)"
    Write-Host "SeekView: $($word.ActiveWindow.View.SeekView)"
    Write-Host "ShowDraft: $($word.ActiveWindow.View.Draft)"
    Write-Host "ShowAll: $($word.ActiveWindow.View.ShowAll)"
    Write-Host "ShowHiddenText: $($word.ActiveWindow.View.ShowHiddenText)"
    Write-Host "VerticalPercentScrolled: $($word.ActiveWindow.VerticalPercentScrolled)"
    Write-Host "HorizontalPercentScrolled: $($word.ActiveWindow.HorizontalPercentScrolled)"
    
    $doc.Close([ref]$false)
} finally {
    $word.Quit()
}
