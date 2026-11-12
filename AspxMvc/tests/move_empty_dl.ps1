$d = "$env:USERPROFILE\Downloads"
New-Item -ItemType Directory -Force "$d\_vacios_1027" | Out-Null
Get-ChildItem $d -File | Where-Object { $_.Name -match '1027' -and $_.Length -eq 0 } | ForEach-Object { try { Move-Item $_.FullName "$d\_vacios_1027\$($_.Name)" -Force; "movido: " + $_.Name } catch { "EN USO (cierra Word): " + $_.Name } }
