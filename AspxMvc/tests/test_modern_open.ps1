$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $docPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\test_converted_modern.docx"
    $doc = $word.Documents.Open($docPath)
    Write-Host "Modern doc opened: $($doc.Name)"
    Write-Host "Compatibility: $($doc.CompatibilityMode)"
    Write-Host "Shapes count: $($doc.Shapes.Count)"
    Write-Host "InlineShapes count: $($doc.InlineShapes.Count)"
    
    $doc.Close([ref]$false)
} finally {
    $word.Quit()
}
