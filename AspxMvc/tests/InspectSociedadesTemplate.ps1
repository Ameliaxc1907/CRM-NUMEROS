$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $readOnly = $true
    $doc1Path = 'c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx'
    $doc1 = $word.Documents.Open($doc1Path, [System.Type]::Missing, [ref]$readOnly)
    Write-Output "=== Plantilla Sociedades ==="
    Write-Output "Paragraphs: $($doc1.Paragraphs.Count)"
    Write-Output "Tables: $($doc1.Tables.Count)"
    Write-Output "Length: $($doc1.Content.Text.Length)"
    Write-Output "Snippet: $($doc1.Content.Text.Substring(0, [Math]::Min(300, $doc1.Content.Text.Length)))"
    $doc1.Close([ref]$false)
} catch {
    Write-Output "Error: $($_.Exception.Message)"
} finally {
    $word.Quit()
}
