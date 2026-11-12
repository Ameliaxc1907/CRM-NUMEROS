Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$persist = (Get-FileHash "Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx" -Algorithm SHA256).Hash
"PERSISTIDA Solicitud SHA256=$persist"
$persistC = (Get-FileHash "Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Carta_Responsabilidad_CD_Orden_1027.docx" -Algorithm SHA256).Hash
"PERSISTIDA Carta     SHA256=$persistC"
$roots = @("$env:USERPROFILE\Downloads","$env:USERPROFILE\Desktop","$env:USERPROFILE\Documents")
$files = Get-ChildItem $roots -Recurse -File -ErrorAction SilentlyContinue | Where-Object { $_.Name -match '(Solicitud_Devolucion_SRI|Carta_Responsabilidad_CD).*1027' }
foreach ($f in $files) {
    $h = (Get-FileHash $f.FullName -Algorithm SHA256).Hash
    "---- {0} | {1} B | {2} | SHA256={3}" -f $f.FullName, $f.Length, $f.LastWriteTime, $h
    "     igual a persistida: " + (($h -eq $persist) -or ($h -eq $persistC))
    try {
        $zip = [System.IO.Compression.ZipFile]::OpenRead($f.FullName)
        $e = $zip.GetEntry("word/document.xml")
        $sr = New-Object System.IO.StreamReader($e.Open()); $xml = $sr.ReadToEnd(); $sr.Close()
        $txt = (([regex]::Matches($xml,'<w:t[^>]*>([^<]*)</w:t>') | ForEach-Object { $_.Groups[1].Value }) -join '')
        "     document.xml={0} B | texto={1} chars | tablas={2} | contiene TEST_ARRASTRE={3}" -f $e.Length, $txt.Length, ([regex]::Matches($xml,'<w:tbl>')).Count, $txt.Contains('TEST_ARRASTRE')
        "     zone/MOTW: " + ((Get-Content "$($f.FullName)" -Stream Zone.Identifier -ErrorAction SilentlyContinue) -join ' ')
        $zip.Dispose()
    } catch { "     ERROR ZIP: " + $_.Exception.Message }
}
if (-not $files) { "No se encontraron descargas de 1027 en Downloads/Desktop/Documents" }
