Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$cd = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Carta_CD_SRI.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($cd)
$entry = $zip.GetEntry("word/settings.xml")
if ($entry) {
    $xml = (New-Object System.IO.StreamReader($entry.Open())).ReadToEnd()
    Write-Output "=== Carta CD word/settings.xml ==="
    Write-Output $xml
}

$entryRecip = $zip.GetEntry("word/recipientData.xml")
if ($entryRecip) {
    $xml = (New-Object System.IO.StreamReader($entryRecip.Open())).ReadToEnd()
    Write-Output "`n=== Carta CD word/recipientData.xml ==="
    Write-Output $xml
}

$zip.Dispose()
