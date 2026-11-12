Select-String -Path Site1.Master -Pattern 'UpdatePanel|ScriptManager|ContentPlaceHolder|ContentTemplate|ChildrenAsTriggers|UpdateMode' | ForEach-Object { "{0}: {1}" -f $_.LineNumber, $_.Line.Trim() }
"=== AnalisisArrastre.aspx: contenedor del boton (lineas 1835-1860) ==="
Get-Content GestionTributaria\AnalisisArrastre.aspx | Select-Object -Skip 1834 -First 26
"=== ClientIDMode / postback scripts ==="
Select-String -Path GestionTributaria\AnalisisArrastre.aspx -Pattern 'ClientIDMode|__doPostBack|form\.target|beforeunload|app-loader|PageRequestManager' | Select-Object -First 15 | ForEach-Object { "{0}: {1}" -f $_.LineNumber, $_.Line.Trim() }
