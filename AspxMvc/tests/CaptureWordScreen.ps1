Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

$word = New-Object -ComObject Word.Application
$word.Visible = $true
$word.WindowState = 1 # wdWindowStateMaximize
$docPath = 'c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027.docx'
$readOnly = $true
$doc = $word.Documents.Open($docPath, [System.Type]::Missing, [ref]$readOnly)

Start-Sleep -Seconds 3

$bounds = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
$bmp = New-Object System.Drawing.Bitmap($bounds.Width, $bounds.Height)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($bounds.Location, [System.Drawing.Point]::Empty, $bounds.Size)
$bmp.Save("c:\Users\ameli\source\repos\CRM\AspxMvc\tests\word_screenshot.png")
$g.Dispose()
$bmp.Dispose()

$doc.Close([ref]$false)
$word.Quit()
Write-Output "Screenshot saved successfully!"
