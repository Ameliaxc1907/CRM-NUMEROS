$word = New-Object -ComObject Word.Application
$word.Visible = $false
try {
    $srcDocx = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Solicitud_Devolucion_SRI_PN_No_Obligados.docx"
    $convertedDocx = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\test_converted_modern.docx"
    
    $doc = $word.Documents.Open($srcDocx)
    Write-Output "Original Compatibility: $($doc.CompatibilityMode)"
    
    # Convert to latest Word version
    $doc.Convert()
    Write-Output "New Compatibility after Convert(): $($doc.CompatibilityMode)"
    
    $doc.SaveAs([ref]$convertedDocx, [ref]16) # wdFormatXMLDocument (latest)
    $doc.Close([ref]$false)
    Write-Output "Successfully saved converted modern docx!"
} catch {
    Write-Output "Error: $($_.Exception.Message)"
} finally {
    $word.Quit()
}
