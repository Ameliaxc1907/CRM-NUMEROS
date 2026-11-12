$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $docPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
    $doc = $word.Documents.Open($docPath)
    
    Write-Host "doc.Background.Fill.Visible: $($doc.Background.Fill.Visible)"
    Write-Host "doc.Background.Fill.Type: $($doc.Background.Fill.Type)"
    Write-Host "doc.Background.Fill.ForeColor: $($doc.Background.Fill.ForeColor.RGB)"
    Write-Host "doc.Background.Fill.BackColor: $($doc.Background.Fill.BackColor.RGB)"
    
    for ($i = 1; $i -le $doc.Shapes.Count; $i++) {
        $s = $doc.Shapes.Item($i)
        Write-Host "Shape ${i}: Name=$($s.Name), Visible=$($s.Visible), Fill.Visible=$($s.Fill.Visible), Fill.ForeColor=$($s.Fill.ForeColor.RGB), Fill.BackColor=$($s.Fill.BackColor.RGB)"
    }

    $doc.Close([ref]$false)
} finally {
    $word.Quit()
}
