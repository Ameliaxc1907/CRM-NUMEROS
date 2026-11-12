Add-Type -AssemblyName System.Drawing

$img = [System.Drawing.Image]::FromFile("C:\Users\ameli\.gemini\antigravity\brain\71d5822d-1a88-4b27-ba1a-44cd77eecf79\.user_uploaded\media_1794499267644_cc7ae573.png")
Write-Output "Image size: $($img.Width) x $($img.Height)"
$bmp = New-Object System.Drawing.Bitmap($img)
# Sample pixels inside the box (e.g. x=350, y=300)
for ($y = 200; $y -lt 400; $y += 50) {
    for ($x = 250; $x -lt 650; $x += 100) {
        $c = $bmp.GetPixel($x, $y)
        Write-Output "Pixel at ($x, $y): R=$($c.R), G=$($c.G), B=$($c.B)"
    }
}
$bmp.Dispose()
$img.Dispose()
