$t = "tests\diagnostico_1027\download_trace.log"
if (Test-Path $t) { "=== TRACE ==="; Get-Content $t } else { "NO EXISTE traza: $t" }
"=== persistidos ==="
Get-ChildItem "Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE" -Filter *.docx | ForEach-Object { "{0} | {1} B | {2} | {3}" -f $_.Name,$_.Length,$_.LastWriteTime,(Get-FileHash $_.FullName -Algorithm SHA256).Hash }
"=== Downloads recientes ==="
Get-ChildItem "$env:USERPROFILE\Downloads" -File | Where-Object { $_.LastWriteTime -gt (Get-Date).AddMinutes(-15) } | ForEach-Object { $h = try { (Get-FileHash $_.FullName -Algorithm SHA256).Hash } catch { 'EN USO' }; "{0} | {1} B | {2} | {3}" -f $_.Name,$_.Length,$_.LastWriteTime,$h }
