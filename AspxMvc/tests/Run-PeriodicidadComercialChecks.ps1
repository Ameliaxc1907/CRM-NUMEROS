param([switch]$CompileMarkup)
$ErrorActionPreference = 'Stop'
$periodicidadRoot = Split-Path $PSScriptRoot -Parent
$periodicidadChecks = '$periodicidadRoot = ''' + $periodicidadRoot.Replace("'", "''") + "';" + @'
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Web,System.Data
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $periodicidadRoot 'bin/AspxMvc.dll'))
$rule=$assembly.GetType('AspxMvc.Clases.PeriodicidadComercialServicio',$true)
$flags=[Reflection.BindingFlags]'Instance,NonPublic'
$checks=0
function Check($ok,$message) { if(-not $ok){throw $message}; $script:checks++ }
function Rule($method,[object[]]$arguments) { return $rule.GetMethod($method).Invoke($null,$arguments) }
$expected=@(@(88,@(1,4)),@(82,@(7)),@(85,@(1,4)),@(86,@(1,4)),@(87,@(1,4)),@(51,@(7,4)),@(52,@(7,4)),@(53,@(7,4)),@(58,@(7,4)),@(60,@(7,4,2,6)),@(61,@(7,4,2,6)),@(73,@(7,4)),@(74,@(7,4)),@(97,@(7,4)),@(66,@(4,7)),@(67,@(4,7)),@(68,@(4,7)),@(69,@(4,7)),@(70,@(1,4)))
$names=@{1='MENSUAL';2='TRIMESTRAL';4='OCASIONAL';5='N/A';6='SEMESTRAL';7='ANUAL'}
function Catalog {
 $combo=[Activator]::CreateInstance([Web.UI.WebControls.DropDownList])
 foreach($id in @(1,2,4,5,6,7)){ $combo.Items.Add((New-Object Web.UI.WebControls.ListItem($names[$id],$id.ToString()))) }
 return $combo
}
foreach($case in $expected){
 $service=[int]$case[0]; $allowed=[int[]]$case[1]
 Check (((Rule 'Opciones' @($service)) -join ',') -eq ($allowed -join ',')) ('Opciones y orden: '+$service)
 foreach($period in @(0,1,2,4,5,6,7,99)) { Check ((Rule 'Valida' @($service,[int]$period,0,0)) -eq ($allowed -contains $period)) 'Rechazar frecuencias incompatibles en ventas nuevas' }
 $combo=Catalog; $combo.SelectedValue='5'
 Check ((Rule 'Preparar' @($combo.psobject.BaseObject,$service,$service,5)) -eq 5 -and $combo.SelectedValue -eq '5') 'Periodicidad histórica conservada'
 $combo=Catalog; $combo.SelectedValue='5'
 $prepared=Rule 'Preparar' @($combo.psobject.BaseObject,$service,0,0)
 Check ($prepared -eq $(if($allowed.Count -eq 1){$allowed[0]}else{0})) 'Selección única automática o limpieza de una frecuencia incompatible'
}
foreach($service in @(54,57,62,64,77,78,79,80,81,83,84,90,91,94,119,127,999)) {
 Check ($null -eq (Rule 'Opciones' @([int]$service))) 'Servicios ajenos conservan su comportamiento'
 Check (Rule 'Valida' @([int]$service,6,0,0)) 'No introducir validaciones en servicios ajenos'
}
$context=New-Object Web.HttpContext((New-Object Web.HttpRequest('','http://localhost/','')),(New-Object Web.HttpResponse((New-Object IO.StringWriter))))
[Web.HttpContext]::Current=$context
$session=New-Object Web.SessionState.HttpSessionStateContainer('periodicidad-prueba',(New-Object Web.SessionState.SessionStateItemCollection),(New-Object Web.HttpStaticObjectsCollection),20,$true,[Web.HttpCookieMode]::UseCookies,[Web.SessionState.SessionStateMode]::InProc,$false)
[Web.SessionState.SessionStateUtility]::AddHttpSessionStateToContext($context,$session)
$context.Session['modulo']='COMERCIAL'
$widgetType=$assembly.GetType('AspxMvc.Controls.PeriodicidadServicioInfo',$true)
$entityType=$assembly.GetType('AspxMvc.Datos.GTCLIENTESSERVICIOS',$true)
function Fixture($pageType,$service,$period,$old) {
 $page=[Activator]::CreateInstance($pageType)
 [Web.UI.Page].GetField('_request',$flags).SetValue($page,$context.Request)
 $combo=[Activator]::CreateInstance([Web.UI.WebControls.DropDownList]); $combo.Items.Add((New-Object Web.UI.WebControls.ListItem('Servicio',$service.ToString())))
 $pageType.GetField('ddlServicios',$flags).SetValue($page,$combo)
 $periodCombo=Catalog; $periodCombo.SelectedValue=if($null -eq $period -or $periodCombo.Items.FindByValue($period.ToString()) -eq $null){'1'}else{$period.ToString()}
 $pageType.GetField('ddlPeriodicidad',$flags).SetValue($page,$periodCombo.psobject.BaseObject)
 $label=[Activator]::CreateInstance([Web.UI.WebControls.Label]); $label.Text=if($old){'777'}else{'0'}
 $pageType.GetField('lblIdVenta',$flags).SetValue($page,$label)
 $widget=[Activator]::CreateInstance($widgetType)
 $radios=[Activator]::CreateInstance([Web.UI.WebControls.RadioButtonList]); $widgetType.GetField('opciones',$flags).SetValue($widget,$radios); $widget.Controls.Add($radios)
 $history=[Activator]::CreateInstance([Web.UI.WebControls.Label]); $widgetType.GetField('historica',$flags).SetValue($widget,$history); $widget.Controls.Add($history)
 $pageType.GetField('infoPeriodicidadComercial',$flags).SetValue($page,$widget)
 if($pageType.FullName -eq 'AspxMvc.GTVENTAS') {
  $parent=[Activator]::CreateInstance([Web.UI.WebControls.Panel]); $placeholder=[Activator]::CreateInstance([Web.UI.WebControls.PlaceHolder]); $placeholder.ID='contabilidadPeriodicidadAnterior'; $parent.Controls.Add($placeholder); $parent.Controls.Add($widget); $page.Controls.Add($parent)
  $pageType.GetField('pnlContabilidadVentasPanel',$flags).SetValue($page,$parent)
 }else{ $page.Controls.Add($widget) }
 if($old){
  $entity=[Activator]::CreateInstance($entityType); $entity.sec=777; $entity.idServicio=$service; $entity.periodicidad=$period; $entity.estado='PROCESADO'
  [void]$pageType.GetMethod('RecordarPeriodicidadComercial',$flags).Invoke($page,@($entity))
 }
 [void]$pageType.GetMethod('PrepararPeriodicidadComercial',$flags).Invoke($page,$null)
 return @{Page=$page;Combo=$periodCombo;Widget=$widget;Radios=$radios;History=$history}
}
foreach($typeName in @('AspxMvc.GTVENTAS','AspxMvc.GestionTributaria.GTVENTASEDICION')){
 $pageType=$assembly.GetType($typeName,$true)
 foreach($case in $expected){
  $service=[int]$case[0]; $allowed=[int[]]$case[1]
  $fixture=Fixture $pageType $service 1 $false
  $visualOrder = @(1,2,6,7,4) | Where-Object { $allowed -contains $_ }
  Check (($fixture.Radios.Items.Value -join ',') -eq ($visualOrder -join ',')) 'Tarjetas con las mismas opciones, en orden mensual, trimestral, semestral, anual y ocasional'
  foreach($period in $allowed){
   $fixture.Radios.SelectedValue=$period.ToString()
   [void]$pageType.GetMethod('PeriodicidadComercialCambio',$flags).Invoke($fixture.Page,@($fixture.Widget,[EventArgs]::Empty))
   Check ($fixture.Combo.SelectedValue -eq $period.ToString()) 'La tarjeta actualiza la periodicidad usada por el guardado existente'
   $persisted=$pageType.GetMethod('PeriodicidadComercialParaGuardar',$flags).Invoke($fixture.Page,$null)
   Check ($persisted -eq $period) 'Valor que se guarda en GTCLIENTESSERVICIOS.periodicidad'
   $saved=[Activator]::CreateInstance($entityType); $saved.sec=777; $saved.idServicio=$service; $saved.periodicidad=$persisted
   $reload=Fixture $pageType $saved.idServicio $saved.periodicidad $true
   Check ($reload.Radios.SelectedValue -eq $period.ToString()) 'Recuperación de la opción al editar la venta'
  }
  foreach($historical in @(5,99,$null)){
   $old=Fixture $pageType $service $historical $true
   $preserved=$pageType.GetMethod('PeriodicidadComercialParaGuardar',$flags).Invoke($old.Page,$null)
   Check ($preserved -eq $historical -and $old.History.Visible) 'No sobrescribir ventas históricas con N/A, periodicidad fuera de catálogo o nula'
   [void]$pageType.GetMethod('LimpiarPeriodicidadComercialTemporal',$flags).Invoke($old.Page,$null)
   Check (($old.Combo.Items.Value -join ',') -eq '1,2,4,5,6,7') 'Restaurar el catálogo al cambiar de servicio, sin opciones temporales históricas'
  }
 }
 foreach($module in @('ANALISIS','COBRANZA','EXPERTICIA')){
  $context.Session['modulo']=$module
  $fixture=Fixture $pageType 88 6 $false
  Check (-not $fixture.Widget.Visible -and $fixture.Combo.SelectedValue -eq '6') 'No afectar otros módulos'
 }
 $context.Session['modulo']='COMERCIAL'
 $invalid=Fixture $pageType 85 1 $false; $invalid.Combo.SelectedValue='6'
 $arguments=if($typeName -eq 'AspxMvc.GTVENTAS'){[object[]]@($false)}else{[object[]]@()}
 Check (-not $pageType.GetMethod('ValidarPeriodicidadComercial',$flags).Invoke($invalid.Page,$arguments)) 'La validación del formulario rechaza una periodicidad incompatible'
 if($typeName -eq 'AspxMvc.GTVENTAS'){
  [Web.UI.Page].GetField('_request',$flags).SetValue($invalid.Page,(New-Object Web.HttpRequest('','http://localhost/GestionTributaria/GTVENTAS.aspx','modo=COTIZACION')))
  [void]$pageType.GetMethod('PrepararPeriodicidadComercial',$flags).Invoke($invalid.Page,$null)
  Check (-not $invalid.Widget.Visible -and $invalid.Combo.SelectedValue -eq '6') 'Cotizaciones conservan sus parámetros existentes'
 }
}
$newType=$assembly.GetType('AspxMvc.GTVENTAS',$true)
Check (($newType.GetField('ServiciosExcluidosVentaNueva',[Reflection.BindingFlags]'Static,NonPublic').GetValue($null) -join ',') -eq '60,61,66,67,68,69') 'Los seis servicios conservan su ubicación exclusiva en Venta Devoluciones'
Write-Output "$checks comprobaciones correctas de reglas, tarjetas y valores de guardado/recarga en memoria. Sin SQL ni peticiones externas."
'@
& "$env:SystemRoot/System32/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -NonInteractive -Command $periodicidadChecks
if ($LASTEXITCODE -ne 0) { throw 'Fallaron las comprobaciones de periodicidad comercial.' }
if ($CompileMarkup) {
 $periodicidadTemp=Join-Path ([IO.Path]::GetTempPath()) ('crm_periodicidad_checks_'+[Guid]::NewGuid().ToString('N'))
 try {
  [void][IO.Directory]::CreateDirectory((Join-Path $periodicidadTemp 'bin'))
  Get-ChildItem -LiteralPath (Join-Path $periodicidadRoot 'bin') -Filter *.dll | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $periodicidadTemp 'bin') }
  [IO.File]::WriteAllText((Join-Path $periodicidadTemp 'Site1.Master'),'<%@ Master Language="C#" %><html><head runat="server"><asp:ContentPlaceHolder ID="head" runat="server" /></head><body><form runat="server"><asp:ScriptManager runat="server"/><asp:ContentPlaceHolder ID="MainContent" runat="server" /></form></body></html>')
  [IO.File]::WriteAllText((Join-Path $periodicidadTemp 'Web.config'),'<configuration><system.web><compilation targetFramework="4.7.2"/><httpRuntime targetFramework="4.7.2"/><pages><controls><add tagPrefix="telerik" namespace="Telerik.Web.UI" assembly="Telerik.Web.UI"/></controls></pages></system.web></configuration>')
  foreach($relative in @('GestionTributaria/GTVENTAS.aspx','GestionTributaria/GTVENTASEDICION.aspx','Controls/PeriodicidadServicioInfo.ascx')){
   $target=Join-Path $periodicidadTemp $relative; [void][IO.Directory]::CreateDirectory((Split-Path $target -Parent)); Copy-Item -LiteralPath (Join-Path $periodicidadRoot $relative) -Destination $target
  }
  & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\aspnet_compiler.exe' -nologo -v /crm_periodicidad_checks -p $periodicidadTemp
  if($LASTEXITCODE -ne 0){throw 'Falló la compilación de las vistas de periodicidad.'}
  Write-Output 'Vistas de venta y edición y componente compartido compilados en entorno aislado; sin ejecutar Page_Load ni conectar a SQL.'
 }finally{
  $resolved=[IO.Path]::GetFullPath($periodicidadTemp)
  if($resolved.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()),[StringComparison]::OrdinalIgnoreCase) -and [IO.Path]::GetFileName($resolved).StartsWith('crm_periodicidad_checks_')){Remove-Item -LiteralPath $resolved -Recurse -Force}
 }
}
