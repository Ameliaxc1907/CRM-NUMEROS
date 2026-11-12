Add-Type -AssemblyName System.IO.Compression.FileSystem

$filePath = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Carta_CD_SRI.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($filePath)
$entry = $zip.GetEntry("word/settings.xml")
if ($entry) {
    $s = $entry.Open()
    $r = New-Object System.IO.StreamReader($s)
    $xml = $r.ReadToEnd()
    $r.Close()
    if ($xml -match 'compatibilityMode[^>]*w:val="(\d+)"') {
        Write-Output "Carta CD compatibilityMode: $($Matches[1])"
    } else {
        Write-Output "Carta CD: No compatibilityMode setting found"
    }
}
$zip.Dispose()
