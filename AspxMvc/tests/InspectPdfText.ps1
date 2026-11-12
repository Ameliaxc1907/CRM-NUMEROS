Add-Type -Path "c:\Users\ameli\source\repos\CRM\AspxMvc\bin\iTextSharp.dll" -ErrorAction SilentlyContinue

$pdfPath = "c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027_test.pdf"
if (Test-Path $pdfPath) {
    # Read text using iTextSharp if available
    try {
        $reader = New-Object iTextSharp.text.pdf.PdfReader($pdfPath)
        Write-Output "PDF Number of Pages: $($reader.NumberOfPages)"
        for ($page = 1; $page -le $reader.NumberOfPages; $page++) {
            $strategy = New-Object iTextSharp.text.pdf.parser.SimpleTextExtractionStrategy
            $text = [iTextSharp.text.pdf.parser.PdfTextExtractor]::GetTextFromPage($reader, $page, $strategy)
            Write-Output "--- PAGE $page (Length: $($text.Length)) ---"
            Write-Output $text.Substring(0, [Math]::Min(200, $text.Length))
        }
        $reader.Close()
    } catch {
        Write-Output "iTextSharp error: $($_.Exception.Message)"
    }
}
