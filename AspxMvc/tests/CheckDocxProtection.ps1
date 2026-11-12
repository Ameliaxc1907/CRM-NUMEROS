Add-Type -AssemblyName System.IO.Compression.FileSystem

$templatePath = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Solicitud_Devolucion_SRI_PN_No_Obligados.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($templatePath)
foreach ($entry in $zip.Entries) {
    if ($entry.Name.EndsWith('.xml')) {
        $s = $entry.Open()
        $r = New-Object System.IO.StreamReader($s)
        $t = $r.ReadToEnd()
        $r.Close()
        if ($t -match '(documentProtection|readOnly|enforcement|edit)') {
            Write-Output "Found in $($entry.FullName): $($Matches[0])"
        }
    }
}
$zip.Dispose()
