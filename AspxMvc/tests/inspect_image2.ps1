Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Drawing

$docxPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx"
$zip = [System.IO.Compression.ZipFile]::OpenRead($docxPath)

$e2 = $zip.GetEntry("word/media/image2.png")
if ($e2) {
    $ms = New-Object System.IO.MemoryStream
    $e2.Open().CopyTo($ms)
    $img2 = [System.Drawing.Image]::FromStream($ms)
    Write-Host "image2.png: Width=$($img2.Width), Height=$($img2.Height), PixelFormat=$($img2.PixelFormat)"
    $bmp = New-Object System.Drawing.Bitmap($img2)
    $c1 = $bmp.GetPixel(0, 0)
    $c2 = $bmp.GetPixel([int]($bmp.Width/2), [int]($bmp.Height/2))
    Write-Host "Pixel(0,0): R=$($c1.R), G=$($c1.G), B=$($c1.B), A=$($c1.A)"
    Write-Host "Pixel(mid): R=$($c2.R), G=$($c2.G), B=$($c2.B), A=$($c2.A)"
    $bmp.Dispose()
    $img2.Dispose()
    $ms.Dispose()
}
$zip.Dispose()
