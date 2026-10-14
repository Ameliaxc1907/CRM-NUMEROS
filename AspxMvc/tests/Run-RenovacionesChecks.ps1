param([switch]$CompileMarkup)
$ErrorActionPreference = 'Stop'
$renRoot = Split-Path $PSScriptRoot -Parent
$renChecks = '$renRoot = ''' + $renRoot.Replace("'", "''") + "';" + @'
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Web,System.Data,System.Web.Extensions
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $renRoot 'bin/AspxMvc.dll'))
$reglas=$assembly.GetType('AspxMvc.GestionTributaria.RenovacionesReglas',$true)
$static=[Reflection.BindingFlags]'Static,NonPublic'
$instance=[Reflection.BindingFlags]'Instance,NonPublic'
$checks=0
function Check($ok,$message){ if(-not $ok){throw $message}; $script:checks++ }
function Rule($method,[object[]]$arguments){ $reglas.GetMethod($method,$static).Invoke($null,$arguments) }
foreach($start in @([datetime]'2026-01-01',[datetime]'2026-01-31',[datetime]'2024-02-29')){
 foreach($case in @(@(1,1),@(2,3),@(6,6),@(7,12))){
  $period=[int]$case[0]; $months=[int]$case[1]
  $origin=[datetime]::new($start.Year,$start.Month,1)
  $due=@(Rule 'Pendientes' @($start,$period,$origin.AddMonths(24)))
  Check ($due.Count -eq 24/$months) 'Cantidad de renovaciones y recuperación de meses omitidos'
  for($i=0;$i -lt $due.Count;$i++) { Check ($due[$i] -eq $origin.AddMonths(($i+1)*$months) -and $due[$i].Day -eq 1) 'Anclaje al inicio original, siempre al primer día del mes' }
  Check (@(Rule 'Pendientes' @($start,$period,$origin)).Count -eq 0) 'No renovar durante el mes inicial'
  Check (@(Rule 'Pendientes' @($start,$period,$origin.AddMonths(-1))).Count -eq 0) 'No renovar antes del inicio'
  Check ((@(Rule 'Pendientes' @($start,$period,$origin.AddMonths(13))) -join ',') -eq ((@(Rule 'Pendientes' @($start,$period,$origin.AddMonths(13).AddDays(20)))) -join ',')) 'El día de consulta no cambia el período'
 }
}
foreach($id in @(0,3,4,5,99)) { Check (@(Rule 'Pendientes' @([datetime]'2020-01-01',[int]$id,[datetime]'2027-01-01')).Count -eq 0) 'Excluir ocasional, N/A y frecuencias desconocidas' }
Check (@(Rule 'Pendientes' @([datetime]'2026-01-15',6,[datetime]'2026-06-30')).Count -eq 0) 'Un servicio semestral no genera renovaciones antes del sexto mes'
Check ((@(Rule 'Pendientes' @([datetime]'2026-01-15',6,[datetime]'2026-08-01')) -join ',') -eq ([datetime]'2026-07-01').ToString()) 'La renovación semestral vence al comenzar julio y no agrega otra en agosto'
Check (@(Rule 'Pendientes' @([datetime]'2026-07-01',2,[datetime]'2026-09-30')).Count -eq 0) 'Al renovar julio por tres meses no aparecen renovaciones en agosto ni septiembre'
Check ((@(Rule 'Pendientes' @([datetime]'2026-07-01',2,[datetime]'2026-11-01')) -join ',') -eq ([datetime]'2026-10-01').ToString()) 'Al cambiar a trimestral en julio la siguiente renovación aparece en octubre'
foreach($actual in @(@(1,1),@(2,3),@(6,6),@(7,12))){
 $renovado=([datetime]'2026-01-01').AddMonths($actual[1])
 foreach($nueva in @(@(1,1),@(2,3),@(6,6),@(7,12))){
  Check (@(Rule 'Pendientes' @($renovado,[int]$nueva[0],$renovado.AddMonths($nueva[1]).AddDays(-1))).Count -eq 0) 'Cada cambio de periodicidad respeta el nuevo plazo completo'
  $siguientes=@(Rule 'Pendientes' @($renovado,[int]$nueva[0],$renovado.AddMonths(2*$nueva[1])))
  Check ($siguientes.Count -eq 2 -and $siguientes[0] -eq $renovado.AddMonths($nueva[1]) -and $siguientes[1] -eq $renovado.AddMonths(2*$nueva[1])) 'Mensual, trimestral, semestral y anual generan solo sus vencimientos al inicio del mes'
 }
}
foreach($case in @(@('DECLARACIÓN IVA','IVA'),@('DECLARACION RENTA','RENTA'),@('NÓMINA PAQUETE BÁSICO','NOMINA'),@('NOMINA PAQUETE IDEAL','NOMINA'),@('NOMINA PAQUETE PREMIUM','NOMINA'),@('DEVOLUCION IVA TERCERA EDAD','IVA_TERCERA_EDAD'),@('DEVOLUCIÓN DE IVA TERCERA EDAD','IVA_TERCERA_EDAD'),@('DEVOLUCION IVA DISCAPACITADOS','IVA_DISCAPACIDAD'),@('DEVOLUCIÓN IVA DISCAPACIDAD','IVA_DISCAPACIDAD'),@('RECLAMO DE RENTA NATURALES','GENERAL'),@('ANEXO GASTOS PERSONALES','GENERAL'))){
 Check ((Rule 'Categoria' @($case[0])) -eq $case[1]) 'Bandejas excluyentes según catálogo real'
}
Check ((Rule 'RutaVenta' @(123,$true)) -eq '~/GestionTributaria/GTVENTAS.aspx?renovacion=123&modo=DEVOLUCIONES') 'Devoluciones usan exclusivamente el formulario real en su modo correcto'
Check ((Rule 'RutaVenta' @(124,$false)) -eq '~/GestionTributaria/GTVENTAS.aspx?renovacion=124') 'Otros servicios usan la venta normal'
$type=$assembly.GetType('AspxMvc.GestionTributaria.RenovacionPendiente',$true)
foreach($id in @(60,61)){
 $devolucion=[Activator]::CreateInstance($type); $devolucion.Id=123; $devolucion.ServicioId=$id
 Check ($devolucion.Devolucion -and $devolucion.RutaEditar.EndsWith('&modo=DEVOLUCIONES')) 'Ambas bandejas de IVA conservan el formulario Venta Devoluciones'
}
$row=[Activator]::CreateInstance($type); $row.Activa=$true; $row.Estado='CONFIRMADA'; $row.Aceptada=$true; $row.TieneBorrador=$true
Check $row.Elegible 'Borrador revisado y aceptado elegible para el lote'
Check ($row.EstadoVisible -eq 'GESTIONADO') 'Gestión guardada se muestra como Gestionado, antes de generar la venta'
foreach($state in @('PENDIENTE','INACTIVA','RENOVADA')){ $row.Estado=$state; Check (-not $row.Elegible) 'Excluir estados no elegibles del lote' }
$row.Estado='CONFIRMADA'; $row.Activa=$false; Check (-not $row.Elegible) 'Serie inactiva no genera ventas'
$row.Activa=$true; $row.Aceptada=$false; Check (-not $row.Elegible) 'No generar sin aceptación individual'
$row.Aceptada=$true; $row.VentaNuevaId=999; Check (-not $row.Elegible) 'No generar si existe venta vinculada'
$row.VentaNuevaId=$null; $row.TieneBorrador=$false; Check (-not $row.Elegible) 'No generar sin borrador revisado'
$row.Estado='INACTIVA'; Check ($row.EstadoVisible -eq 'INACTIVO') 'Etiqueta de inactividad'
$row.Estado='PENDIENTE'; $row.TieneBorrador=$true
Check ($row.EstadoVisible -eq 'BORRADOR' -and $row.MotivoNoProcesable.Contains('aceptación') -eq $false) 'Un borrador conserva su estado sin generar ventas'
$row.Aceptada=$false
Check ($row.MotivoNoProcesable.Contains('aceptación')) 'Explicar por qué una selección sin aceptación no puede procesarse'
$row.TieneBorrador=$false
Check ($row.MotivoNoProcesable.Contains('guardar')) 'Explicar el formulario pendiente'
$row.Activa=$false
Check ($row.MotivoNoProcesable.Contains('inactiva')) 'Una renovación inactiva se rechaza aunque siga seleccionada'
$row.Activa=$true; $row.Estado='CONFIRMADA'; $row.Aceptada=$true; $row.TieneBorrador=$true
Check ($null -eq $row.MotivoNoProcesable -and $row.Elegible) 'Revisión y aceptación permiten gestionar'
$row.VentaNuevaId=999
Check ($row.MotivoNoProcesable.Contains('generada')) 'Informar que una venta vinculada impide duplicarla'
$row.VentaNuevaId=$null

$pageType=$assembly.GetType('AspxMvc.GTVENTAS',$true)
$root=New-Object Web.UI.WebControls.Panel; $root.ID='formulario'
$text=New-Object Web.UI.WebControls.TextBox; $text.ID='detalle'; $text.Text='Detalle revisado'; $root.Controls.Add($text)
$password=New-Object Web.UI.WebControls.TextBox; $password.ID='password'; $password.TextMode='Password'; $password.Text='no-persistir'; $root.Controls.Add($password)
$label=New-Object Web.UI.WebControls.Label; $label.ID='lblIdVenta'; $label.Text='987'; $root.Controls.Add($label)
$field=New-Object Web.UI.WebControls.HiddenField; $field.ID='ventaOrigen'; $field.Value='987'; $root.Controls.Add($field)
$check=New-Object Web.UI.WebControls.CheckBox; $check.ID='revisado'; $check.Checked=$true; $root.Controls.Add($check)
$list=New-Object Web.UI.WebControls.CheckBoxList; $list.ID='especificos'; foreach($v in @('A','B','C')){$list.Items.Add($v)}; $list.Items[0].Selected=$true; $list.Items[2].Selected=$true; $root.Controls.Add($list)
$combo=New-Object Web.UI.WebControls.DropDownList; $combo.ID='parametro'; $combo.Items.Add('Basico'); $combo.Items.Add('Premium'); $combo.SelectedValue='Premium'; $root.Controls.Add($combo)
$fields=New-Object 'Collections.Generic.Dictionary[string,string]'
[void]$pageType.GetMethod('CapturarCamposRenovacion',$static).Invoke($null,@($root.psobject.BaseObject,$fields.psobject.BaseObject))
Check (-not $fields.ContainsKey($password.UniqueID)) 'No almacenar contraseñas en el borrador'
Check (-not $fields.ContainsKey($label.UniqueID) -and -not $fields.ContainsKey($field.UniqueID)) 'No copiar IDs, estados ni campos ocultos ajenos al formulario'
$text.Text='cambio'; $check.Checked=$false; foreach($item in $list.Items){$item.Selected=$false}; $combo.SelectedValue='Basico'
[void]$pageType.GetMethod('RestaurarCamposRenovacion',$static).Invoke($null,@($root.psobject.BaseObject,$fields.psobject.BaseObject))
Check ($text.Text -eq 'Detalle revisado' -and $check.Checked -and $combo.SelectedValue -eq 'Premium') 'Restaurar los campos específicos del borrador'
Check ($list.Items[0].Selected -and -not $list.Items[1].Selected -and $list.Items[2].Selected) 'Conservar selección múltiple de requisitos propios'
Check ($label.Text -eq '987' -and $field.Value -eq '987') 'Restaurar borrador no modifica identificadores externos'
$context=New-Object Web.HttpContext((New-Object Web.HttpRequest('','http://localhost/GestionTributaria/GTVENTAS.aspx','renovacion=10')),(New-Object Web.HttpResponse((New-Object IO.StringWriter))))
[Web.HttpContext]::Current=$context
$session=New-Object Web.SessionState.HttpSessionStateContainer('renovaciones-prueba',(New-Object Web.SessionState.SessionStateItemCollection),(New-Object Web.HttpStaticObjectsCollection),20,$true,[Web.HttpCookieMode]::UseCookies,[Web.SessionState.SessionStateMode]::InProc,$false)
[Web.SessionState.SessionStateUtility]::AddHttpSessionStateToContext($context,$session)
$context.Session['userName']='Usuario ficticio'; $context.Session['userId']=101; $context.Session['modulo']='EXPERTICIA'
$serviceType=$assembly.GetType('AspxMvc.GestionTributaria.RenovacionesService',$true)
$context.Items['SC_Renovaciones.Permiso|101|GESTIONAR']=$false
$denied=$false; try{[void]$serviceType.GetMethod('ExigirGestion',$static).Invoke($null,@(101))}catch{$denied=$_.Exception.InnerException -is [InvalidOperationException]}
Check $denied 'La autorización de consulta no concede gestión'
$context.Items['SC_Renovaciones.Permiso|101|GESTIONAR']=$true
[void]$serviceType.GetMethod('ExigirGestion',$static).Invoke($null,@(101)); Check $true 'Gestión autorizada en la sesión correcta, usando permisos en memoria'
$observations=$serviceType.GetMethod('ObservacionesBorrador',$static)
$json='{"Campos":{"form$txtObservacion":"Llamar mañana","form$txtEspecificaciones":"Plan revisado","form$password":"no-mostrar","form$txtNumeroComprobante":"no-mostrar"}}'
$observed=$observations.Invoke($null,@($json))
Check ($observed.Contains('Llamar mañana') -and $observed.Contains('Plan revisado') -and -not $observed.Contains('no-mostrar')) 'Historial muestra observaciones sin exponer campos ajenos ni credenciales'
foreach($oldJson in @('null','{}','JSON anterior no válido','')){Check (-not [string]::IsNullOrEmpty($observations.Invoke($null,@($oldJson)))) 'Historial conserva compatibilidad con borradores anteriores'}
$report=$pageType.GetMethod('ResultadoGestionRenovacion',$static).Invoke($null,@($row.psobject.BaseObject,123,'Error <script>'))
Check ($report.Contains('&lt;script&gt;') -and -not $report.Contains('<script>')) 'Codificar el mensaje individual antes de mostrar el resultado del lote'
$traySql=$serviceType.GetMethod('Consulta',$static).Invoke($null,@($false))
$draftSql=$serviceType.GetMethod('Consulta',$static).Invoke($null,@($true))
Check ($traySql.Contains('CAST(NULL AS nvarchar(max)) AS Borrador') -and $traySql.Contains("NULLIF(R.Borrador,'')")) 'Bandeja no descarga el JSON completo y conserva la comprobación de borrador'
Check ($draftSql.Contains('R.Borrador AS Borrador')) 'La edición recupera el borrador completo'
Check ($serviceType.GetMethod('ModuloPermitido',$static).Invoke($null,@($context.psobject.BaseObject))) 'Acceso en Servicio al Cliente con sesión autenticada'
foreach($modulo in @('COMERCIAL','ANALISIS','COBRANZA','')){
 $context.Session['modulo']=$modulo
 Check (-not $serviceType.GetMethod('ModuloPermitido',$static).Invoke($null,@($context.psobject.BaseObject))) 'Rechazar rutas de renovación desde otros módulos'
}
$context.Session['modulo']='EXPERTICIA'
$telerik=[Reflection.Assembly]::LoadFrom((Join-Path $renRoot 'bin/Telerik.Web.UI.dll'))
$registrar=$telerik.GetType('Telerik.Web.SkinRegistrar',$true).GetMethod('RegisterCssReference',([Reflection.BindingFlags]'Static,Public,NonPublic'),$null,[type[]]@([Web.UI.Page],[type],[string],[int]),$null)
foreach($wrapped in @($false,$true)){
 $probe=New-Object Web.UI.Page
 $probeHead=New-Object Web.UI.HtmlControls.HtmlHead
 $probe.Controls.Add($probeHead)
 [Web.UI.Page].GetField('_header',$instance).SetValue($probe,$probeHead)
 $container=$probeHead
 if($wrapped){$container=[Activator]::CreateInstance($telerik.GetType('Telerik.Web.UI.RadCodeBlock')); $probeHead.Controls.Add($container)}
 $container.SetRenderMethodDelegate([Web.UI.RenderMethod]{param($writer,$control)})
 $blocked=$false
 try{[void]$registrar.Invoke($null,@($probe.psobject.BaseObject,$telerik.GetType('Telerik.Web.UI.RadFormDecorator'),'/head-probe.css',0))}
 catch{
  if($_.Exception.InnerException -isnot [Web.HttpException]){throw}
  $blocked=$_.Exception.InnerException.Message.Contains('RadCodeBlock')
 }
 Check ($blocked -eq (-not $wrapped)) 'Reproducir el error real de SkinRegistrar con código directo y resolverlo con RadCodeBlock'
 if($wrapped){Check ($probeHead.Controls.Count -eq 2) 'Telerik inserta su CSS sin bloquear la colección del encabezado'}
}
$page=[Activator]::CreateInstance($pageType)
[Web.UI.Page].GetField('_request',$instance).SetValue($page,$context.Request)
$principal=New-Object Web.UI.WebControls.Label; $principal.Text='101'
$shared=New-Object Web.UI.WebControls.DropDownList
foreach($id in @('0','101','202')){$shared.Items.Add((New-Object Web.UI.WebControls.ListItem($id,$id)))}
$pageType.GetField('lblIdVendedor',$instance).SetValue($page,$principal.psobject.BaseObject)
$pageType.GetField('cbxVendedor2',$instance).SetValue($page,$shared.psobject.BaseObject)
$normalizeSeller=$pageType.GetMethod('NormalizarVendedorCompartidoRenovacion',$instance)
$shared.SelectedValue='101'; [void]$normalizeSeller.Invoke($page,$null)
Check ($shared.SelectedValue -eq '0' -and $principal.Text -eq '101') 'La precarga de renovación elimina el compartido duplicado y conserva al principal'
$shared.SelectedValue='202'; [void]$normalizeSeller.Invoke($page,$null)
Check ($shared.SelectedValue -eq '202') 'Conservar un vendedor compartido distinto del principal'
$shared.SelectedValue='0'; [void]$normalizeSeller.Invoke($page,$null)
Check ($shared.SelectedValue -eq '0') 'Mantener la renovación sin vendedor compartido cuando no corresponde'
$principal.Text=''; $shared.SelectedValue='202'; [void]$normalizeSeller.Invoke($page,$null)
Check ($shared.SelectedValue -eq '202') 'No retirar un compartido si no hay identidad del principal para compararlo'
$row.ClienteId=101; $row.ServicioId=61; $row.PeriodicidadId=7; $row.Proceso='ORIGINAL-FICTICIO'
$pageType.GetField('renovacionActual',$instance).SetValue($page,$row.psobject.BaseObject)
$accepted=New-Object Web.UI.WebControls.CheckBox
$pageType.GetField('chkRenovacionAceptada',$instance).SetValue($page,$accepted.psobject.BaseObject)
$dtoType=$pageType.GetNestedType('VentaServicioPendiente',[Reflection.BindingFlags]::NonPublic)
$dto=[Activator]::CreateInstance($dtoType); $dto.IdCliente=101; $dto.IdServicio=61; $dto.Periodicidad=7; $dto.Proceso='NUEVO-FICTICIO'
$listType=[Collections.Generic.List[object]].GetGenericTypeDefinition().MakeGenericType($dtoType)
$sales=[Activator]::CreateInstance($listType); $sales.Add($dto)
$guard=$pageType.GetMethod('ValidarGuardadoRenovacion',$instance)
$rejected=$false; try{[void]$guard.Invoke($page,@($sales,'PENDIENTE'))}catch{$rejected=$_.Exception.InnerException -is [InvalidOperationException]}
Check $rejected 'Bloquear generación individual desde el editor'
$accepted.Checked=$true
$rejected=$false; try{[void]$guard.Invoke($page,@($sales,'PENDIENTE'))}catch{$rejected=$_.Exception.InnerException -is [InvalidOperationException]}
Check $rejected 'La aceptación en el editor permite guardar la gestión, pero no crear ventas individualmente'
[Web.UI.Page].GetField('_request',$instance).SetValue($page,(New-Object Web.HttpRequest('','http://localhost/GestionTributaria/GTVENTAS.aspx','renovacionesLote=lote-ficticio')))
$accepted.Checked=$false
$rejected=$false; try{[void]$guard.Invoke($page,@($sales,'PENDIENTE'))}catch{$rejected=$_.Exception.InnerException -is [InvalidOperationException]}
Check $rejected 'El lote también exige la aceptación del cliente'
$accepted.Checked=$true
[void]$guard.Invoke($page,@($sales,'PENDIENTE')); Check $true 'Permitir confirmar identidad correcta y aceptación explícita desde el lote, sin guardar en SQL'
$rejected=$false; try{[void]$guard.Invoke($page,@($sales,'INCOMPLETA'))}catch{$rejected=$_.Exception.InnerException -is [InvalidOperationException]}
Check $rejected 'Un borrador no crea ventas incompletas fuera de Renovaciones'
foreach($property in @('IdCliente','IdServicio','Periodicidad','Proceso')){
 $old=$dto.$property; $dto.$property=if($property -eq 'Proceso'){'ORIGINAL-FICTICIO'}else{999}
 $rejected=$false; try{[void]$guard.Invoke($page,@($sales,'PENDIENTE'))}catch{$rejected=$_.Exception.InnerException -is [InvalidOperationException]}
 Check $rejected 'Bloquear cliente/servicio/frecuencia ajenos o reutilización del proceso original'
 $dto.$property=$old
}
foreach($period in @(2,6,7,4)){
 $dto.Periodicidad=$period
 [void]$guard.Invoke($page,@($sales,'PENDIENTE'))
 Check $true 'Permitir cambiar a otra periodicidad autorizada del mismo servicio al confirmar el lote'
}
$dto.Periodicidad=7
$mode=$pageType.GetMethod('EsModoDevoluciones',$instance)
$modeField=$pageType.GetField('modoDevolucionRenovacion',$instance)
$modeField.SetValue($page,$true); Check ($mode.Invoke($page,$null)) 'El lote activa el modo Venta Devoluciones para cada servicio que lo requiere'
$modeField.SetValue($page,$false); Check (-not $mode.Invoke($page,$null)) 'El siguiente servicio normal conserva su modo normal'
$periods=New-Object Web.UI.WebControls.DropDownList
foreach($case in @(@(1,'Mensual'),@(2,'Trimestral'),@(6,'Semestral'),@(7,'Anual'),@(4,'Ocasional'))){$periods.Items.Add((New-Object Web.UI.WebControls.ListItem($case[1],$case[0].ToString())))}
$pageType.GetField('ddlPeriodicidad',$instance).SetValue($page,$periods.psobject.BaseObject)
$widgetType=$assembly.GetType('AspxMvc.Controls.PeriodicidadServicioInfo',$true)
$widget=[Activator]::CreateInstance($widgetType)
$radios=New-Object Web.UI.WebControls.RadioButtonList; $radios.ID='opciones'; $widget.Controls.Add($radios); $widgetType.GetField('opciones',$instance).SetValue($widget,$radios.psobject.BaseObject)
$history=New-Object Web.UI.WebControls.Label; $widgetType.GetField('historica',$instance).SetValue($widget,$history.psobject.BaseObject)
$pageType.GetField('infoPeriodicidadComercial',$instance).SetValue($page,$widget)
$applyPeriod=$pageType.GetMethod('AplicarPeriodicidadRenovacion',$instance)
$row.PeriodicidadId=6
foreach($period in @(2,6,7,4)){
 $periods.SelectedValue='1'
 [void]$applyPeriod.Invoke($page,@($row.psobject.BaseObject,[int]$period))
 Check ($periods.SelectedValue -eq $period.ToString() -and $widget.Seleccion -eq $period) 'Restaurar y mostrar la periodicidad elegida, sin imponer la anterior'
 Check ($periods.Enabled -and $radios.Enabled -and $row.PeriodicidadId -eq 6) 'Permitir editar la periodicidad sin modificar aún la serie original'
}
Check (($radios.Items.Value -join ',') -eq '2,6,7,4') 'La renovación conserva las opciones del servicio y su orden visual'
$draftType=$pageType.GetNestedType('BorradorRenovacion')
$draft=[Activator]::CreateInstance($draftType); $draft.Periodicidad=2; $draft.Proceso='PROCESO-FICTICIO'; $draft.Campos=$fields
$serializer=New-Object Web.Script.Serialization.JavaScriptSerializer
$reload=$serializer.Deserialize($serializer.Serialize($draft),$draftType)
[void]$applyPeriod.Invoke($page,@($row.psobject.BaseObject,[int]$reload.Periodicidad))
Check ($reload.Periodicidad -eq 2 -and $widget.Seleccion -eq 2) 'La periodicidad elegida sobrevive a guardar y reabrir el borrador'
Check ($null -eq $serializer.Deserialize('{"Proceso":"ANTERIOR","Campos":{}}',$draftType).Periodicidad) 'Los borradores anteriores siguen siendo compatibles'
[Web.HttpContext]::Current=$null
$years=New-Object Web.UI.WebControls.DropDownList; $years.Items.Add('2024')
$months=New-Object Web.UI.WebControls.DropDownList; foreach($m in 1..12){$months.Items.Add($m.ToString())}
[void]$pageType.GetMethod('AjustarPeriodoRenovacion',$static).Invoke($null,@($years.psobject.BaseObject,$months.psobject.BaseObject,'2024','12',3))
Check ($years.SelectedValue -eq '2025' -and $months.SelectedValue -eq '3') 'Desplazar período fiscal respetando su separación respecto del inicio'

$sidebar=$assembly.GetType('AspxMvc.Clases.SidebarOrden',$true)
$menu=New-Object Data.DataTable; foreach($col in @('id','padre','descripcion','url')){[void]$menu.Columns.Add($col)}
[void]$menu.Rows.Add('800','','RENOVACIONES','~/GestionTributaria/Renovaciones.aspx')
[void]$menu.Rows.Add('801','800','IVA','~/GestionTributaria/Renovaciones.aspx?categoria=IVA')
[void]$menu.Rows.Add('802','800','RENTA','~/GestionTributaria/Renovaciones.aspx?categoria=RENTA')
[void]$menu.Rows.Add('803','800','NOMINA','~/GestionTributaria/Renovaciones.aspx?categoria=NOMINA')
[void]$menu.Rows.Add('804','','VENTAS','~/GestionTributaria/GTVENTAS.aspx')
[void]$menu.Rows.Add('805','800','RENOVACIONES GENERALES','~/GestionTributaria/Renovaciones.aspx?categoria=GENERAL')
[void]$menu.Rows.Add('806','800','DEVOLUCION IVA TERCERA EDAD','~/GestionTributaria/Renovaciones.aspx?categoria=IVA_TERCERA_EDAD')
[void]$menu.Rows.Add('807','800','DEVOLUCION IVA DISCAPACIDAD','~/GestionTributaria/Renovaciones.aspx?categoria=IVA_DISCAPACIDAD')
[void]$menu.Rows.Add('808','800','GESTIONAR','~/GestionTributaria/Renovaciones.aspx?vista=GESTIONAR')
[void]$menu.Rows.Add('809','800','CONSULTAR','~/GestionTributaria/Renovaciones.aspx?vista=CONSULTAR')
$sc=$sidebar.GetMethod('FiltrarPorModulo').Invoke($null,@($menu.psobject.BaseObject,'EXPERTICIA'))
Check ($sc.Rows.Count -eq 3) 'Servicio al Cliente conserva padre y dos vistas sin Ventas ni categorías antiguas'
foreach($view in @('CONSULTAR','GESTIONAR')){
 Check (@($sc.Rows | Where-Object {$_.url -eq ('~/GestionTributaria/Renovaciones.aspx?vista='+$view)}).Count -eq 1) 'Acceso lateral explícito y sin duplicados para las dos vistas'
}
foreach($module in @('COMERCIAL','ANALISIS','COBRANZA')){
 $filtered=$sidebar.GetMethod('FiltrarPorModulo').Invoke($null,@($menu.psobject.BaseObject,$module))
 Check (@($filtered.Rows | Where-Object { $_.url -like '*Renovaciones.aspx*' }).Count -eq 0) 'No exponer renovaciones en otros módulos'
}
$masterType=$assembly.GetType('AspxMvc.Site1',$true)
$renderAlert=$masterType.GetMethod('HtmlAlertaRenovaciones',$static)
$alert=$renderAlert.Invoke($null,@(3,'/GestionTributaria/Renovaciones.aspx?vista=GESTIONAR','101|202610|3'))
Check ($alert.Contains('Existen 3 renovaciones que requieren confirmación o gestión durante este mes.') -and $alert.Contains('vista=GESTIONAR')) 'La franja y el popup de renovaciones muestran el contador y el acceso correcto'
Check ($alert.Contains("id='crmRenovacionesModal'") -and -not $alert.Contains("id='crmReturnModal'")) 'La nueva alerta tiene identidad independiente y conserva la alerta de devueltas'
Check ([string]::IsNullOrEmpty($renderAlert.Invoke($null,@(0,'/GestionTributaria/Renovaciones.aspx?vista=GESTIONAR','vacio')))) 'No fabricar alertas cuando no hay renovaciones del mes'
$safeAlert=$renderAlert.Invoke($null,@(1,'/GestionTributaria/Renovaciones.aspx?vista=GESTIONAR',"clave' onfocus='invalido"))
Check ($safeAlert.Contains('&#39;') -and -not $safeAlert.Contains("onfocus='invalido")) 'Codificar la clave de la alerta antes de insertarla en el HTML'
$master=[Activator]::CreateInstance($masterType)
$radType=$assembly.GetType('AspxMvc.GTVENTAS',$true).GetField('rdgRequisitos',$instance).FieldType.Assembly
$menuType=$radType.GetType('Telerik.Web.UI.RadMenu',$true); $itemType=$radType.GetType('Telerik.Web.UI.RadMenuItem',$true)
$radMenu=[Activator]::CreateInstance($menuType)
$parent=[Activator]::CreateInstance($itemType); $parent.Text='RENOVACIONES'; $parent.NavigateUrl='~/GestionTributaria/Renovaciones.aspx'
$child=[Activator]::CreateInstance($itemType); $child.Text='IVA'; $child.NavigateUrl='~/GestionTributaria/Renovaciones.aspx?categoria=IVA'; $parent.Items.Add($child); $radMenu.Items.Add($parent)
$other=[Activator]::CreateInstance($itemType); $other.Text='OTROS'; $other.NavigateUrl='~/Principal.aspx'; $other.Items.Add([Activator]::CreateInstance($itemType)); $radMenu.Items.Add($other)
[void]$masterType.GetMethod('PrepararMenuLateral',$instance).Invoke($master,@($radMenu.Items,0))
Check ($parent.CssClass.Contains('side-renovaciones')) 'Conservar la identificación del grupo Renovaciones'
Check ([string]::IsNullOrEmpty($other.NavigateUrl)) 'Los otros grupos de navegación conservan su comportamiento'
$servicioCliente=[Activator]::CreateInstance($itemType); $servicioCliente.Text='SERVICIO AL CLIENTE'; $radMenu.Items.Add($servicioCliente)
$historial=[Activator]::CreateInstance($itemType); $historial.Text='HISTORIAL'; $radMenu.Items.Add($historial)
$parent.Items.Clear()
foreach($category in @('IVA_DISCAPACIDAD','NOMINA','RENTA','IVA','IVA_TERCERA_EDAD','GENERAL')){
 $access=[Activator]::CreateInstance($itemType); $access.Text=$category; $access.NavigateUrl='~/GestionTributaria/Renovaciones.aspx?categoria='+$category; $parent.Items.Add($access)
}
foreach($view in @('GESTIONAR','CONSULTAR')){
 $access=[Activator]::CreateInstance($itemType); $access.Text=$view; $access.NavigateUrl='~/GestionTributaria/Renovaciones.aspx?vista='+$view; $parent.Items.Add($access)
}
$ordenar=$sidebar.GetMethod('OrdenarRenovaciones')
[void]$ordenar.Invoke($null,@($radMenu.Items,'COMERCIAL'))
Check ($radMenu.Items[0] -eq $parent -and $parent.Items[0].Text -eq 'IVA_DISCAPACIDAD') 'No cambiar orden de otros módulos'
[void]$ordenar.Invoke($null,@($radMenu.Items,'EXPERTICIA'))
Check (($radMenu.Items | ForEach-Object {$_.Text}) -join ',' -eq 'OTROS,SERVICIO AL CLIENTE,RENOVACIONES,HISTORIAL') 'Renovaciones inmediatamente debajo de Servicio al Cliente, conservando orden relativo de otros menús'
Check (($parent.Items | ForEach-Object {$_.Text}) -join ',' -eq 'CONSULTAR,GESTIONAR') 'Consultar primero, Gestionar después y sin los seis accesos antiguos'
Check ($parent.Items.Count -eq 2 -and $radMenu.Items.Count -eq 4 -and [string]::IsNullOrEmpty($parent.NavigateUrl)) 'Conservar otros grupos y usar el padre únicamente para desplegar las dos vistas'

$trayType=$assembly.GetType('AspxMvc.GestionTributaria.Renovaciones',$true)
$tray=[Activator]::CreateInstance($trayType)
[Web.UI.Page].GetField('_request',$instance).SetValue($tray,(New-Object Web.HttpRequest('','http://localhost/GestionTributaria/Renovaciones.aspx','vista=CONSULTAR')))
$trayType.GetField('disponible',$instance).SetValue($tray,$true)
foreach($event in @('Seleccion_Changed','GuardarGestion_Click','Gestionar_Click')){
 [void]$trayType.GetMethod($event,$instance).Invoke($tray,@($null,[EventArgs]::Empty)); Check $true 'Consultar rechaza eventos de gestión antes de acceder a datos'
}
$initialMonth=New-Object Web.UI.WebControls.TextBox
$trayType.GetField('txtMes',$instance).SetValue($tray,$initialMonth.psobject.BaseObject)
foreach($query in @('vista=GESTIONAR&mes=2026-10','vista=GESTIONAR','vista=CONSULTAR&mes=2024-02')){
 $initialMonth.Text=''
 [Web.UI.Page].GetField('_request',$instance).SetValue($tray,(New-Object Web.HttpRequest('','http://localhost/GestionTributaria/Renovaciones.aspx',$query)))
 [void]$trayType.GetMethod('AplicarMesInicial',$instance).Invoke($tray,$null)
 $expected=if($query.Contains('2026-10')){'2026-10'}elseif($query.Contains('2024-02')){'2024-02'}else{''}
 Check ($initialMonth.Text -eq $expected) 'El acceso por alerta aplica su mes y el menú sin mes conserva todos los períodos'
}
[Web.UI.Page].GetField('_request',$instance).SetValue($tray,(New-Object Web.HttpRequest('','http://localhost/GestionTributaria/Renovaciones.aspx','vista=GESTIONAR&mes=2026-99')))
$rejected=$false; try{[void]$trayType.GetMethod('AplicarMesInicial',$instance).Invoke($tray,$null)}catch{$rejected=$_.Exception.InnerException -is [InvalidOperationException]}
Check $rejected 'Rechazar un mes inválido antes de realizar la consulta'
$sqlErrorCtor=[Data.SqlClient.SqlError].GetConstructor($instance,$null,[type[]]@([int],[byte],[byte],[string],[string],[string],[int]),$null)
$sqlFactory=[Data.SqlClient.SqlException].GetMethod('CreateException',$static,$null,[type[]]@([Data.SqlClient.SqlErrorCollection],[string]),$null)
foreach($code in @(-2,208)){
 $sqlErrors=[Activator]::CreateInstance([Data.SqlClient.SqlErrorCollection],$true)
 $sqlError=$sqlErrorCtor.Invoke(@([int]$code,[byte]0,[byte]16,'servidor de prueba','detalle interno no debe mostrarse','prueba',1))
 [void][Data.SqlClient.SqlErrorCollection].GetMethod('Add',$instance).Invoke($sqlErrors,@($sqlError))
 $sqlException=$sqlFactory.Invoke($null,@($sqlErrors,'prueba'))
 $wrapped=New-Object InvalidOperationException('Error exterior',$sqlException)
 $message=$trayType.GetMethod('MensajeError',$static).Invoke($null,@($wrapped.psobject.BaseObject))
 Check ($message.Contains('SQL '+$code) -and -not $message.Contains('detalle interno')) 'Mostrar el código real del error SQL incluso cuando está envuelto, sin inventar scripts faltantes'
}

$schema=[IO.File]::ReadAllText((Join-Path $renRoot 'db/20261014_001_renovaciones.sql'))
$menus=[IO.File]::ReadAllText((Join-Path $renRoot 'db/20261014_002_menu_renovaciones.sql'))
$additionalMenus=[IO.File]::ReadAllText((Join-Path $renRoot 'db/20261014_003_submenus_renovaciones.sql'))
$service=[IO.File]::ReadAllText((Join-Path $renRoot 'GestionTributaria/RenovacionesService.cs'))
$save=[IO.File]::ReadAllText((Join-Path $renRoot 'GestionTributaria/GTVENTAS.MultiServicio.cs'))
$newMenus=[IO.File]::ReadAllText((Join-Path $renRoot 'db/20261014_005_menu_renovaciones_consulta_gestion.sql')).Replace("''", "'")
$selection=[IO.File]::ReadAllText((Join-Path $renRoot 'db/20261014_004_seleccion_renovaciones.sql'))
$management=[IO.File]::ReadAllText((Join-Path $renRoot 'GestionTributaria/RenovacionesService.Gestion.cs'))
$batch=[IO.File]::ReadAllText((Join-Path $renRoot 'GestionTributaria/GTVENTAS.Renovaciones.cs'))
$markup=[IO.File]::ReadAllText((Join-Path $renRoot 'GestionTributaria/Renovaciones.aspx'))
$masterMarkup=[IO.File]::ReadAllText((Join-Path $renRoot 'Site1.Master'))
$realHead=[regex]::Match($masterMarkup,'(?ims)^[ \t]*<head\s+runat="server">.*?^[ \t]*</head>[ \t]*\r?$').Value
Check (-not [string]::IsNullOrEmpty($realHead)) 'Localizar el encabezado real del master'
$headOutsideCodeBlocks=[regex]::Replace($realHead,'(?is)<telerik:RadCodeBlock\b[^>]*>.*?</telerik:RadCodeBlock>','')
Check (-not ($headOutsideCodeBlocks -match '<%(?!@|#|--|\$)')) 'El encabezado real no contiene bloques de renderizado fuera de RadCodeBlock'
Check ($markup.IndexOf('ID="pnlAccionesGestion"') -gt $markup.IndexOf('</telerik:RadGrid>')) 'Guardar y Gestionar quedan después de la tabla y su paginación'
Check ($masterMarkup.IndexOf('ID="litRenovaciones"') -gt $masterMarkup.IndexOf('ID="litTramitesDevueltos"')) 'La franja de renovaciones queda debajo de devueltas'
Check ($management.Contains("R.Estado='CONFIRMADA'") -and $management.Contains('R.Id NOT IN(') -and $management.Contains('R.Aceptada=1')) 'Persistir la selección exige estado gestionado y aceptación; permite desmarcar registros anteriores'
Check ($selection.Contains('PRIMARY KEY(UsuarioId,RenovacionId)')) 'La selección persistente pertenece a un usuario y a una renovación'
Check ($management.Contains('WHERE UsuarioId=@usuario AND Seleccionada=1') -and $management.Contains('SET Seleccionada=@seleccionada,FechaModificacion=SYSUTCDATETIME()')) 'Guardar y recuperar selecciones por usuario sin alterar otros borradores'
Check ($service.Contains('UsuarioId=@usuario AND RenovacionId=@id AND Seleccionada=1') -and $service.Contains('UPDATE dbo.SC_RenovacionSeleccion SET Seleccionada=0')) 'Validar la selección bajo bloqueo y desmarcar solamente al confirmar la misma transacción'
Check ($batch.Contains('seleccion.Contains(id)') -and $batch.Contains('fila.MotivoNoProcesable') -and $batch.Contains('ResultadoGestionRenovacion(fila, id,')) 'El lote comprueba selección, preparación y motivos por registro'
Check ($newMenus.Contains("tipo='RENOLD'") -and $newMenus.Contains('M.id<>@Padre') -and $newMenus.Contains('SC_RenovacionMenuCambio')) 'Migración acotada a los hijos anteriores con respaldo reversible'
Check ($newMenus.Contains('JOIN @Origen O ON O.Id=P.idMenu') -and $newMenus.Contains('JOIN @Origen O ON O.Id=P.mac_idmenu')) 'Heredar únicamente los permisos de la rama anterior de Renovaciones'
Check ($schema.Contains('UNIQUE(SerieId,Periodo)') -and $schema.Contains('UNIQUE(VentaOriginalId)') -and $schema.Contains('CREATE UNIQUE INDEX UX_SC_Renovacion_Venta')) 'Restricciones persistentes contra períodos, raíces y ventas duplicadas'
Check ($service.Contains('WITH(UPDLOCK,HOLDLOCK)') -and $service.Contains('Version=@version')) 'Guardia transaccional y control de versiones para doble clic/lotes concurrentes'
Check ($save.IndexOf('RenovacionesService.Bloquear') -lt $save.IndexOf('contexto.GTCLIENTESSERVICIOS.Add') -and $save.IndexOf('RenovacionesService.VincularVenta') -lt $save.IndexOf('transaccion.Commit()')) 'Vínculo y nueva venta dentro de la misma transacción del guardado existente'
Check ($save.Contains('VentasFlujoService.PrepararVentaNueva(idRegistro, idUsuario, estadoOrdenDevolucion)')) 'Mantener el direccionamiento normal de la venta'
Check ($service.Contains('NOT EXISTS(SELECT 1 FROM dbo.SC_Renovacion R WHERE R.VentaNuevaId=V.sec)')) 'Las ventas renovadas no se convierten en nuevas series'
Check ($menus.Contains("M.tipo='EXPERTICIA'") -and $menus.Contains('U.tipoUsuario IN(5,8)')) 'Asignaciones limitadas al nuevo menú de Servicio al Cliente'
Check (-not ($menus -match '(?im)^\s*(UPDATE|DELETE|DROP)\s')) 'Script de menú incremental sin modificar/eliminar permisos existentes'
Check ($additionalMenus.Contains('P.idMenu=@Padre') -and $additionalMenus.Contains('P.mac_idmenu=@Padre')) 'Los tres accesos heredan únicamente los permisos del padre Renovaciones'
Check (-not ($additionalMenus -match '(?im)^\s*(UPDATE|DELETE|DROP)\s')) 'Script adicional no modifica ni elimina menús o permisos previos'
Check (-not ($schema -match '(?im)^\s*(UPDATE|DELETE|DROP)\s+(?:dbo\.)?(GTCLIENTESSERVICIOS|CLIENTES|MENU|MENUACCESO|GTPAGOS)\b')) 'No alterar datos de ventas, clientes o pagos históricos'
Write-Output "$checks comprobaciones de reglas, borradores, bandejas y contratos transaccionales correctas; sin conectar a SQL."
'@
# La entrada estándar evita el límite de 32767 caracteres de la línea de comandos de Windows.
$renPayload=[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes($renChecks))
$renPayload | & "$env:SystemRoot/System32/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -NonInteractive -Command '. ([scriptblock]::Create([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String([Console]::In.ReadToEnd()))))'
if($LASTEXITCODE -ne 0){throw 'Fallaron las verificaciones de renovaciones.'}
if($CompileMarkup){
 $renTemp=Join-Path ([IO.Path]::GetTempPath()) ('crm_renovaciones_checks_'+[Guid]::NewGuid().ToString('N'))
 try{
  [void][IO.Directory]::CreateDirectory((Join-Path $renTemp 'bin'))
  Get-ChildItem -LiteralPath (Join-Path $renRoot 'bin') -Filter *.dll | ForEach-Object{Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $renTemp 'bin')}
  $actualMaster=[IO.File]::ReadAllText((Join-Path $renRoot 'Site1.Master'))
  $actualHead=[regex]::Match($actualMaster,'(?ims)^[ \t]*<head\s+runat="server">.*?^[ \t]*</head>[ \t]*\r?$').Value
  if([string]::IsNullOrEmpty($actualHead)){throw 'No se encontró el encabezado real del master.'}
  [IO.File]::WriteAllText((Join-Path $renTemp 'Site1.Master'),'<%@ Master Language="C#" %><html>'+$actualHead+'<body><form runat="server"><asp:ScriptManager runat="server"/><asp:ContentPlaceHolder ID="MainContent" runat="server" /></form></body></html>')
  [IO.File]::WriteAllText((Join-Path $renTemp 'Web.config'),'<configuration><system.web><compilation targetFramework="4.7.2"/><httpRuntime targetFramework="4.7.2"/><pages><controls><add tagPrefix="telerik" namespace="Telerik.Web.UI" assembly="Telerik.Web.UI"/></controls></pages></system.web></configuration>')
  foreach($relative in @('GestionTributaria/Renovaciones.aspx','GestionTributaria/GTVENTAS.aspx','Controls/PeriodicidadServicioInfo.ascx')){
   $target=Join-Path $renTemp $relative; [void][IO.Directory]::CreateDirectory((Split-Path $target -Parent)); Copy-Item -LiteralPath (Join-Path $renRoot $relative) -Destination $target
  }
  & 'C:/Windows/Microsoft.NET/Framework64/v4.0.30319/aspnet_compiler.exe' -nologo -v /crm_renovaciones_checks -p $renTemp
  if($LASTEXITCODE -ne 0){throw 'Falló la compilación de vistas de renovaciones.'}
  Write-Output 'ASPX de renovaciones y venta compilados con el encabezado real del master, sin ejecutar Page_Load ni SQL.'
 }finally{
  $resolved=[IO.Path]::GetFullPath($renTemp)
  if($resolved.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()),[StringComparison]::OrdinalIgnoreCase) -and [IO.Path]::GetFileName($resolved).StartsWith('crm_renovaciones_checks_')){Remove-Item -LiteralPath $resolved -Recurse -Force}
 }
}
