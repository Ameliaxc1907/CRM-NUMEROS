$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $docPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
    $doc = $word.Documents.Open($docPath, [ref]$false, [ref]$true)
    
    Write-Host "Paragraphs count: $($doc.Paragraphs.Count)"
    Write-Host "Tables count: $($doc.Tables.Count)"
    Write-Host "Shapes count: $($doc.Shapes.Count)"
    Write-Host "InlineShapes count: $($doc.InlineShapes.Count)"
    
    for ($i = 1; $i -le [Math]::Min(15, $doc.Paragraphs.Count); $i++) {
        $p = $doc.Paragraphs.Item($i)
        $txt = $p.Range.Text.Trim()
        $fontColor = $p.Range.Font.Color
        $fontHidden = $p.Range.Font.Hidden
        $fontSize = $p.Range.Font.Size
        $fontName = $p.Range.Font.Name
        Write-Host "P ${i}: Font=$fontName, Size=$fontSize, Color=$fontColor, Hidden=$fontHidden | Text: $txt"
    }
    
    for ($i = 1; $i -le $doc.Shapes.Count; $i++) {
        $s = $doc.Shapes.Item($i)
        Write-Host "Shape ${i}: Name=$($s.Name), Type=$($s.Type), Top=$($s.Top), Left=$($s.Left), Width=$($s.Width), Height=$($s.Height), ZOrder=$($s.ZOrderPosition)"
    }

    $doc.Close([ref]$false)
} finally {
    $word.Quit()
}
