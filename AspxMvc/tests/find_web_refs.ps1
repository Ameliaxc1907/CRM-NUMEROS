Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

# Let's inspect everything in Solicitud_Devolucion_SRI_Orden_1027.docx that mentions "web" or "browser" or "div"
$docxPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($docxPath)

foreach ($entry in $zip.Entries) {
    if ($entry.Name.EndsWith('.xml')) {
        $reader = New-Object System.IO.StreamReader($entry.Open())
        $content = $reader.ReadToEnd()
        $reader.Close()
        
        if ($content -match '(optimizeForBrowser|webSettings|bodyDiv|w:div|frameset)') {
            Write-Host "Found browser/web reference in $($entry.FullName): $($Matches[0])"
        }
    }
}
$zip.Dispose()
