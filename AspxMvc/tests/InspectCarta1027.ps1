$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $docPath = 'c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Carta_Responsabilidad_CD_Orden_1027.docx'
    $readOnly = $true
    $doc = $word.Documents.Open($docPath, [System.Type]::Missing, [ref]$readOnly)
    Write-Output "=== CARTA CD 1027 ==="
    Write-Output "Paragraphs: $($doc.Paragraphs.Count)"
    Write-Output "Tables: $($doc.Tables.Count)"
    Write-Output "Story length: $($doc.Content.Text.Length)"
    Write-Output "First 250 chars: $($doc.Content.Text.Substring(0, [Math]::Min(250, $doc.Content.Text.Length)))"
    $doc.Close([ref]$false)
} catch {
    Write-Output "Error: $($_.Exception.Message)"
} finally {
    $word.Quit()
}
