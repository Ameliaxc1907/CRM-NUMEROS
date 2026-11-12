Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$dir = "Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE"
Get-ChildItem $dir -File | ForEach-Object {
    "{0} | {1} B | {2} | SHA256={3}" -f $_.Name, $_.Length, $_.LastWriteTime, (Get-FileHash $_.FullName -Algorithm SHA256).Hash
}
foreach ($n in "Solicitud_Devolucion_SRI_Orden_1027.docx","Carta_Responsabilidad_CD_Orden_1027.docx") {
    $zip = [System.IO.Compression.ZipFile]::OpenRead((Resolve-Path "$dir\$n"))
    $sr = New-Object System.IO.StreamReader($zip.GetEntry("word/document.xml").Open()); $xml = $sr.ReadToEnd(); $sr.Close(); $zip.Dispose()
    $txt = [regex]::Matches($xml,'<w:t[^>]*>([^<]*)</w:t>') | ForEach-Object { $_.Groups[1].Value }
    "{0}: texto total={1} chars" -f $n, (($txt -join '').Length)
}
