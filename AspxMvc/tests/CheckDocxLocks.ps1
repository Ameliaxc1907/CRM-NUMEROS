Add-Type -AssemblyName System.IO.Compression.FileSystem

$filePath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($filePath)
foreach ($entry in $zip.Entries) {
    if ($entry.Name.EndsWith('.xml')) {
        $s = $entry.Open()
        $r = New-Object System.IO.StreamReader($s)
        $t = $r.ReadToEnd()
        $r.Close()
        if ($t -match '(<[^>]*(?:protect|lock|read|restrict|perm)[^>]*>)') {
            Write-Output "In $($entry.FullName): $($Matches[1])"
        }
    }
}
$zip.Dispose()
