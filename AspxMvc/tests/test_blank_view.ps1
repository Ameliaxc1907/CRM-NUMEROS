$word = New-Object -ComObject Word.Application
$word.Visible = $true
try {
    $doc = $word.Documents.Add()
    Write-Host "New blank doc View Type = $($doc.ActiveWindow.View.Type)"
    Write-Host "New blank doc Pages = $($doc.ActiveWindow.ActivePane.Pages.Count)"
    $doc.Close([ref]$false)
} finally {
    $word.Quit()
}
