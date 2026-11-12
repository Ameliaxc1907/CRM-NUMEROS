$src = "Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE"
$dst = "tests\diagnostico_1027"
New-Item -ItemType Directory -Force $dst | Out-Null
$mine = "Carta_Clean.docx","carta_clean.pdf","Solicitud_Devolucion_SRI_Orden_1027_patched.docx","Solicitud_Devolucion_SRI_Orden_1027_test.pdf","test_export.pdf","test_word_export.html","verify_carta.pdf","verify_solicitud.pdf"
foreach ($n in $mine) { if (Test-Path "$src\$n") { Move-Item "$src\$n" "$dst\$n" -Force; "movido: $n" } }
"--- quedan en la carpeta de entregables:"
Get-ChildItem $src -File | Select-Object -ExpandProperty Name
