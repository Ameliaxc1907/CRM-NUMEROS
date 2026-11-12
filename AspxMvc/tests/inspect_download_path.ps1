"=== ASPX: botones y UpdatePanel ==="
Select-String -Path GestionTributaria\AnalisisArrastre.aspx -Pattern 'btnDescargarSolicitudOficialDocx|btnDescargarCartaCdDocx|UpdatePanel|PostBackTrigger|AsyncPostBackTrigger|ScriptManager|Triggers' | ForEach-Object { "{0}: {1}" -f $_.LineNumber, $_.Line.Trim() }
"=== Master / Web.config: compresion, modulos, filtros ==="
Select-String -Path Web.config -Pattern 'urlCompression|httpCompression|<modules|<add name|bufferOutput|Filter' | ForEach-Object { "{0}: {1}" -f $_.LineNumber, $_.Line.Trim() }
"=== Global.asax / filtros Response ==="
Get-ChildItem -Recurse -Include Global.asax.cs,*.cs -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch '\\(bin|obj|tests|packages)\\' } | Select-String -Pattern 'Response\.Filter|SuppressContent|Response\.End\(' | Select-Object -First 25 | ForEach-Object { "{0}:{1}: {2}" -f $_.Path.Replace((Get-Location).Path,''), $_.LineNumber, $_.Line.Trim() }
