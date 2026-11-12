$word = New-Object -ComObject Word.Application
$word.Visible = $true
try {
    $docPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
    $doc = $word.Documents.Open($docPath)
    Write-Host "Visible Word: Solicitud View Type = $($doc.ActiveWindow.View.Type)"
    Write-Host "Pages in ActivePane: $($doc.ActiveWindow.ActivePane.Pages.Count)"
    
    $doc.Close([ref]$false)
} finally {
    $word.Quit()
}
