Add-Type -AssemblyName System.IO.Compression.FileSystem

$filePath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($filePath)
$entry = $zip.GetEntry("word/document.xml")
if ($entry -ne $null) {
    $stream = $entry.Open()
    $reader = New-Object System.IO.StreamReader($stream)
    $xml = $reader.ReadToEnd()
    $reader.Close()
    Write-Output "document.xml length: $($xml.Length)"
    Write-Output "Contains TEST_ARRASTRE: $($xml.Contains('TEST_ARRASTRE'))"
    Write-Output "Contains RUC: $($xml.Contains('0999999003001'))"
    Write-Output "Contains placeholders: $($xml.Contains('{{'))"
    
    # Check paragraphs and runs
    [xml]$x = $xml
    $paragraphs = $x.SelectNodes("//*[local-name()='p']")
    Write-Output "Paragraphs count: $($paragraphs.Count)"
    $tables = $x.SelectNodes("//*[local-name()='tbl']")
    Write-Output "Tables count: $($tables.Count)"
} else {
    Write-Output "word/document.xml NOT found!"
}
$zip.Dispose()
