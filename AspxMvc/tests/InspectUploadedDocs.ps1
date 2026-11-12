$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $readOnly = $true
    $doc1Path = 'C:\Users\ameli\.gemini\antigravity\brain\71d5822d-1a88-4b27-ba1a-44cd77eecf79\.user_uploaded\media_1794499351495_9e653de5.doc'
    $doc1 = $word.Documents.Open($doc1Path, [System.Type]::Missing, [ref]$readOnly)
    Write-Output "=== media_1794499351495_9e653de5.doc (PN NO OBLIGADOS) ==="
    Write-Output "Paragraphs: $($doc1.Paragraphs.Count)"
    Write-Output "Tables: $($doc1.Tables.Count)"
    Write-Output "Length: $($doc1.Content.Text.Length)"
    Write-Output "Snippet: $($doc1.Content.Text.Substring(0, [Math]::Min(300, $doc1.Content.Text.Length)))"
    $doc1.Close([ref]$false)

    $doc2Path = 'C:\Users\ameli\.gemini\antigravity\brain\71d5822d-1a88-4b27-ba1a-44cd77eecf79\.user_uploaded\media_1794499351495_2ad827cb.doc'
    $doc2 = $word.Documents.Open($doc2Path, [System.Type]::Missing, [ref]$readOnly)
    Write-Output "`n=== media_1794499351495_2ad827cb.doc (SOCIEDADES Y OBLIGADOS) ==="
    Write-Output "Paragraphs: $($doc2.Paragraphs.Count)"
    Write-Output "Tables: $($doc2.Tables.Count)"
    Write-Output "Length: $($doc2.Content.Text.Length)"
    Write-Output "Snippet: $($doc2.Content.Text.Substring(0, [Math]::Min(300, $doc2.Content.Text.Length)))"
    $doc2.Close([ref]$false)

    $doc3Path = 'C:\Users\ameli\.gemini\antigravity\brain\71d5822d-1a88-4b27-ba1a-44cd77eecf79\.user_uploaded\media_1794499351495_fb74bb90.docx'
    $doc3 = $word.Documents.Open($doc3Path, [System.Type]::Missing, [ref]$readOnly)
    Write-Output "`n=== media_1794499351495_fb74bb90.docx (CARTA CD) ==="
    Write-Output "Paragraphs: $($doc3.Paragraphs.Count)"
    Write-Output "Tables: $($doc3.Tables.Count)"
    Write-Output "Length: $($doc3.Content.Text.Length)"
    Write-Output "Snippet: $($doc3.Content.Text.Substring(0, [Math]::Min(300, $doc3.Content.Text.Length)))"
    $doc3.Close([ref]$false)

} catch {
    Write-Output "Error: $($_.Exception.Message)"
} finally {
    $word.Quit()
}
