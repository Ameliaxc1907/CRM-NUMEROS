$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $readOnly = $true
    
    # 1. Solicitud 1027
    $solPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
    $docSol = $word.Documents.Open($solPath, [System.Type]::Missing, [ref]$readOnly)
    Write-Output "=== SOLICITUD 1027 ==="
    Write-Output "Paragraphs: $($docSol.Paragraphs.Count)"
    Write-Output "Compatibility: $($docSol.CompatibilityMode)"
    Write-Output "Story length: $($docSol.Content.Text.Length)"
    Write-Output "Snippet: $($docSol.Content.Text.Substring(0, [Math]::Min(250, $docSol.Content.Text.Length)))"
    $docSol.Close([ref]$false)

    # 2. Carta CD 1027
    $cdPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Carta_Responsabilidad_CD_Orden_1027.docx"
    $docCd = $word.Documents.Open($cdPath, [System.Type]::Missing, [ref]$readOnly)
    Write-Output "`n=== CARTA CD 1027 ==="
    Write-Output "Paragraphs: $($docCd.Paragraphs.Count)"
    Write-Output "Compatibility: $($docCd.CompatibilityMode)"
    Write-Output "Story length: $($docCd.Content.Text.Length)"
    Write-Output "Snippet: $($docCd.Content.Text.Substring(0, [Math]::Min(250, $docCd.Content.Text.Length)))"
    $docCd.Close([ref]$false)

} catch {
    Write-Output "Error: $($_.Exception.Message)"
} finally {
    $word.Quit()
}
