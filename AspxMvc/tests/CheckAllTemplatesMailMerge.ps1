Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$files = @(
    "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Solicitud_Devolucion_SRI_PN_No_Obligados.docx",
    "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Solicitud_Devolucion_SRI_Sociedades_y_Obligados.docx",
    "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Carta_CD_SRI.docx"
)

foreach ($f in $files) {
    $zip = [System.IO.Compression.ZipFile]::OpenRead($f)
    $entry = $zip.GetEntry("word/settings.xml")
    if ($entry) {
        $xml = (New-Object System.IO.StreamReader($entry.Open())).ReadToEnd()
        $hasMailMerge = $xml.Contains("<w:mailMerge>")
        Write-Output "$([System.IO.Path]::GetFileName($f)): Has mailMerge = $hasMailMerge"
        if ($hasMailMerge) {
            if ($xml -match '<w:connectString[^>]*w:val="([^"]*)"') {
                Write-Output "   connectString: $($Matches[1].Substring(0, [Math]::Min(100, $Matches[1].Length)))"
            }
        }
    }
    $zip.Dispose()
}
