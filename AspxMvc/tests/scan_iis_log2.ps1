$log = "C:\Users\ameli\.gemini\antigravity\brain\71d5822d-1a88-4b27-ba1a-44cd77eecf79\.system_generated\tasks\task-12297.log"
$lines = Get-Content $log
$lines[355..380] | ForEach-Object { $_.Substring(0,[Math]::Min(300,$_.Length)) }
"=== archivos ==="
Get-ChildItem "Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE" -File | Where-Object { $_.Name -match 'docx' } | ForEach-Object { "{0} | {1} B | {2} | {3}" -f $_.Name,$_.Length,$_.LastWriteTime,(Get-FileHash $_.FullName -Algorithm SHA256).Hash }
Get-ChildItem "$env:USERPROFILE\Downloads" -File | Where-Object { $_.LastWriteTime -gt (Get-Date).AddMinutes(-30) } | ForEach-Object { "DL: {0} | {1} B | {2} | {3}" -f $_.Name,$_.Length,$_.LastWriteTime,(Get-FileHash $_.FullName -Algorithm SHA256).Hash }
