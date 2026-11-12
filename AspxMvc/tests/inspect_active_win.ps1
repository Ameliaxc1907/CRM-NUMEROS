$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $docPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
    $doc = $word.Documents.Open($docPath)
    $win = $doc.ActiveWindow
    
    Write-Host "Window Caption: $($win.Caption)"
    Write-Host "View Type: $($win.View.Type)"
    Write-Host "View Zoom: $($win.View.Zoom.Percentage)%"
    Write-Host "View Draft: $($win.View.Draft)"
    Write-Host "Pages count: $($win.Panes.Item(1).Pages.Count)"
    
    for ($p = 1; $p -le $win.Panes.Item(1).Pages.Count; $p++) {
        $page = $win.Panes.Item(1).Pages.Item($p)
        Write-Host "Page ${p}: Left=$($page.Left), Top=$($page.Top), Width=$($page.Width), Height=$($page.Height)"
    }
    
    $doc.Close([ref]$false)
} finally {
    $word.Quit()
}
