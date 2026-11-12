Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$cd = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Carta_Responsabilidad_CD_Orden_1027.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($cd)
Write-Output "=== PARTS IN CARTA CD ==="
foreach ($e in $zip.Entries) { Write-Output $e.FullName }

$docXml = (New-Object System.IO.StreamReader($zip.GetEntry("word/document.xml").Open())).ReadToEnd()
Write-Output "Has pict: $($docXml.Contains('<w:pict'))"
Write-Output "Has drawing: $($docXml.Contains('<w:drawing'))"
Write-Output "Has tbl: $($docXml.Contains('<w:tbl'))"
Write-Output "Has p: $($docXml.Contains('<w:p'))"

$zip.Dispose()
