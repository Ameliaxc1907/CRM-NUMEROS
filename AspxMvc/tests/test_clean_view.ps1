$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $docPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\tests\clean_modern_word.docx"
    $doc = $word.Documents.Open($docPath)
    Write-Host "clean_modern_word.docx View Type: $($doc.ActiveWindow.View.Type)"
    $doc.Close([ref]$false)
} finally {
    $word.Quit()
}
