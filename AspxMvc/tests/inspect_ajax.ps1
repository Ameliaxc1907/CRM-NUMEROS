foreach ($f in "Site1.Master","GestionTributaria\AnalisisArrastre.aspx") {
  "=== $f ==="
  Select-String -Path $f -Pattern 'RadAjaxManager|RadAjaxPanel|AjaxSetting|UpdatedControls|InitiatorControl|RadAjaxLoadingPanel|UpdatePanel|EnablePartialRendering|AsyncPostBack' | ForEach-Object { "{0}: {1}" -f $_.LineNumber, $_.Line.Trim() }
}
"=== codebehind: AjaxManager / ScriptManager use ==="
Select-String -Path GestionTributaria\AnalisisArrastre.aspx.cs -Pattern 'RadAjaxManager|ScriptManager|RegisterPostBackControl|IsInAsyncPostBack' | ForEach-Object { "{0}: {1}" -f $_.LineNumber, $_.Line.Trim() }
Select-String -Path Site1.Master.cs -Pattern 'RadAjaxManager|RegisterPostBackControl|IsInAsyncPostBack' | ForEach-Object { "master.cs {0}: {1}" -f $_.LineNumber, $_.Line.Trim() }
