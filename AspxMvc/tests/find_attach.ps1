"=== Attach() call sites ==="
Get-ChildItem -Recurse -Include *.cs,*.asax -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch '\\(bin|obj|tests|packages)\\' } | Select-String -Pattern 'AppLoaderResponseFilter' | ForEach-Object { "{0}:{1}: {2}" -f $_.Path.Replace((Get-Location).Path,''), $_.LineNumber, $_.Line.Trim() }
"=== AnalisisArrastre.aspx header ==="
Get-Content GestionTributaria\AnalisisArrastre.aspx -TotalCount 3
"=== git: AppLoaderResponseFilter / Global.asax history ==="
git log --oneline -5 -- Clases/AppLoaderResponseFilter.cs Global.asax.cs
git status --short Clases/AppLoaderResponseFilter.cs Global.asax.cs
