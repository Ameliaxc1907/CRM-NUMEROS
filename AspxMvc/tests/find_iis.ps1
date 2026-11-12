Select-String -Path AspxMvc.csproj -Pattern 'IISUrl|IISExpress|UseIIS|DevelopmentServerPort|CustomServerUrl|OverrideIISAppRootUrl|IISAppRootUrl' | ForEach-Object { $_.Line.Trim() }
Get-ChildItem "$env:USERPROFILE\source\repos\CRM\.vs" -Recurse -Filter applicationhost.config -ErrorAction SilentlyContinue | Select-Object -ExpandProperty FullName
Test-Path "C:\Program Files\IIS Express\iisexpress.exe"
Test-Path "C:\Program Files (x86)\IIS Express\iisexpress.exe"
Select-String -Path "..\.vs\CRM\config\applicationhost.config" -Pattern 'AspxMvc' -Context 0,6 -ErrorAction SilentlyContinue | ForEach-Object { $_.ToString() }
