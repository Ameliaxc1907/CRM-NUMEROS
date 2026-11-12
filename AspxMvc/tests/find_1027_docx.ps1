Get-ChildItem C:\Users\ameli -Recurse -File -Filter '*1027*.docx' -ErrorAction SilentlyContinue |
  Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' } |
  ForEach-Object { "{0} | {1} B | {2} | {3}" -f $_.FullName, $_.Length, $_.LastWriteTime, (Get-FileHash $_.FullName -Algorithm SHA256).Hash }
