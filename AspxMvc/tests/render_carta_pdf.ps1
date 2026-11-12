Add-Type -AssemblyName System.Runtime.WindowsRuntime
$asTaskAction = [System.WindowsRuntimeSystemExtensions].GetMethod("AsTask", [Type[]]@([Windows.Foundation.IAsyncAction]))
$asTaskGeneric = [System.WindowsRuntimeSystemExtensions].GetMethods() | ? { $_.Name -eq 'AsTask' -and $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType.Name -eq 'IAsyncOperation`1' }[0]

Function Await-Op($WinRtTask, $ResultType) {
    $asTask = $asTaskGeneric.MakeGenericMethod($ResultType)
    $netTask = $asTask.Invoke($null, @($WinRtTask))
    $netTask.Wait(-1) | Out-Null
    $netTask.Result
}

Function Await-Action($WinRtAction) {
    $netTask = $asTaskAction.Invoke($null, @($WinRtAction))
    $netTask.Wait(-1) | Out-Null
}

[Windows.Storage.StorageFile, Windows.Storage, ContentType = WindowsRuntime] | Out-Null
[Windows.Data.Pdf.PdfDocument, Windows.Data.Pdf, ContentType = WindowsRuntime] | Out-Null

$pdfPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\carta_clean.pdf"
$file = Await-Op ([Windows.Storage.StorageFile]::GetFileFromPathAsync($pdfPath)) ([Windows.Storage.StorageFile])
$pdf = Await-Op ([Windows.Data.Pdf.PdfDocument]::LoadFromFileAsync($file)) ([Windows.Data.Pdf.PdfDocument])

Write-Host "Carta PDF Pages: $($pdf.PageCount)"

for ($i = 0; $i -lt $pdf.PageCount; $i++) {
    $page = $pdf.GetPage($i)
    $outPng = "c:\Users\ameli\source\repos\CRM\AspxMvc\tests\carta_clean_page_$i.png"
    $targetFile = (New-Item -ItemType File -Path $outPng -Force).FullName
    $outFile = Await-Op ([Windows.Storage.StorageFile]::GetFileFromPathAsync($targetFile)) ([Windows.Storage.StorageFile])
    $stream = Await-Op ($outFile.OpenAsync([Windows.Storage.FileAccessMode]::ReadWrite)) ([Windows.Storage.Streams.IRandomAccessStream])
    Await-Action ($page.RenderToStreamAsync($stream))
    Await-Op ($stream.FlushAsync()) ([System.Boolean]) | Out-Null
    $stream.Dispose()
    $page.Dispose()
    Write-Host "Rendered page $i to $outPng (Size: $((Get-Item $outPng).Length) bytes)"
}
