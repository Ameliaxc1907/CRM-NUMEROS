$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $docPath = 'c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx'
    $htmlPath = 'c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\test_word_export.html'
    $readOnly = $true
    $doc = $word.Documents.Open($docPath, [System.Type]::Missing, [ref]$readOnly)
    $doc.SaveAs([ref]$htmlPath, [ref]10) # 10 = wdFormatFilteredHTML
    $doc.Close([ref]$false)
    Write-Output "Saved to HTML! File size: $((Get-Item $htmlPath).Length)"
    $htmlContent = Get-Content -Path $htmlPath -Raw -Encoding UTF8
    Write-Output "Contains TEST_ARRASTRE: $($htmlContent.Contains('TEST_ARRASTRE'))"
    Write-Output "Contains SRI: $($htmlContent.Contains('SRI'))"
} catch {
    Write-Output "Error: $($_.Exception.Message)"
} finally {
    $word.Quit()
}
