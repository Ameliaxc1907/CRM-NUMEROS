$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $readOnly = $true
    $doc = $word.Documents.Open('c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx', [System.Type]::Missing, [ref]$readOnly)
    Write-Output "Opened successfully!"
    Write-Output "Paragraphs count: $($doc.Paragraphs.Count)"
    Write-Output "Story text length: $($doc.Content.Text.Length)"
    Write-Output "First 200 chars: $($doc.Content.Text.Substring(0, [Math]::Min(200, $doc.Content.Text.Length)))"
    $doc.Close([ref]$false)
} catch {
    Write-Output "Error opening: $($_.Exception.Message)"
} finally {
    $word.Quit()
}
