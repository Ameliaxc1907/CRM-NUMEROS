Get-CimInstance Win32_Process | Where-Object { $_.Name -match 'iisexpress|w3wp|devenv' } | Select-Object ProcessId,Name,CommandLine | Format-List
Get-Item bin\AspxMvc.dll | Select-Object FullName,Length,LastWriteTime | Format-List
"SHA256 bin\AspxMvc.dll: " + (Get-FileHash bin\AspxMvc.dll -Algorithm SHA256).Hash
Get-ChildItem bin -Filter 'AspxMvc*' | Select-Object Name,Length,LastWriteTime | Format-Table
Get-ChildItem "$env:LOCALAPPDATA\Temp\Temporary ASP.NET Files","C:\Windows\Microsoft.NET\Framework64\v4.0.30319\Temporary ASP.NET Files" -ErrorAction SilentlyContinue | Select-Object FullName | Format-Table
Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue | Where-Object { $_.OwningProcess -in (Get-Process iisexpress,w3wp -ErrorAction SilentlyContinue).Id } | Select-Object LocalPort,OwningProcess | Format-Table
