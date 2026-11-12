$bytes = [System.IO.File]::ReadAllBytes('c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\Solicitud_Devolucion_SRI_Orden_1027_test.pdf')
$text = [System.Text.Encoding]::ASCII.GetString($bytes)
Write-Output "PDF Length: $($bytes.Length)"
Write-Output "Contains TEST_ARRASTRE: $($text.Contains('TEST_ARRASTRE'))"
Write-Output "Contains SRI: $($text.Contains('SRI'))"
Write-Output "Contains Rentas: $($text.Contains('Rentas'))"
