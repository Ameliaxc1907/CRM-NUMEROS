param([switch]$CompileMarkup)
$ErrorActionPreference = 'Stop'
$comercialRoot = Split-Path $PSScriptRoot -Parent
$comercialChecks = '$comercialRoot = ''' + $comercialRoot.Replace("'", "''") + "';" + @'
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Web,System.Data
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $comercialRoot 'bin/AspxMvc.dll'))
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$masterType = $assembly.GetType('AspxMvc.Site1',$true)
$menuField = $masterType.GetField('RadMenu1',$flags)
$hideMenu = $masterType.GetMethod('OcultarServiciosComercial',$flags)
$filter = $assembly.GetType('AspxMvc.Clases.SidebarOrden',$true).GetMethod('FiltrarPorModulo')
$checks = 0
function Check($ok,$message) { if (-not $ok) { throw $message }; $script:checks++ }
$table = New-Object Data.DataTable
foreach($column in @('id','padre','descripcion','url')) { [void]$table.Columns.Add($column,[string]) }
foreach($row in @(
 @('64','','SERVICIOS',''), @('65','64','NUEVO','Mantenimientos/ServiciosCliente.aspx?op=nuevo'), @('66','64','CONSULTAS','Mantenimientos/ServiciosCliente.aspx?op=consultas'),
 @('1','','VENTAS',''), @('2','1','NUEVO','GestionTributaria/GTVENTAS.aspx'), @('60','1','VENTA DEVOLUCIONES','GestionTributaria/ventadevoluciones.aspx'),
 @('4','','CLIENTES',''), @('5','4','EDITAR','GestionTributaria/GTClientesEdicion.aspx'), @('6','4','NUEVO','Mantenimientos/Clientes.aspx'),
 @('3','','COTIZACIONES',''), @('62','3','NUEVO','GestionTributaria/GTVENTAS.aspx?modo=COTIZACION'), @('7','','CLIENTE 360','GestionTributaria/Xperticia360.aspx')
)) { [void]$table.Rows.Add($row) }
$filtered = $filter.Invoke($null,@($table.psobject.BaseObject,'COMERCIAL'))
Check ($filtered.Rows.Count -eq 9 -and $filtered.Select("id IN ('64','65','66')").Count -eq 0) 'Filtrado Comercial sin Servicios ni hijos, conservando los otros menús'
Check ($table.Rows.Count -eq 12) 'No se modifica la tabla de menús original'
foreach($module in @('COMERCIAL','comercial','ANALISIS','COBRANZA','EXPERTICIA','CONTABILIDAD','CONFIG')) {
 $master = [Activator]::CreateInstance($masterType)
 $menu = [Activator]::CreateInstance($menuField.FieldType); $menuField.SetValue($master,$menu)
 $itemType = $assembly.GetType('AspxMvc.Site1').Assembly.GetReferencedAssemblies() | Where-Object Name -eq 'Telerik.Web.UI'
 $telerik = [Reflection.Assembly]::Load($itemType)
 $radItem = $telerik.GetType('Telerik.Web.UI.RadMenuItem',$true)
 foreach($name in @('VENTAS','CLIENTES','CLAVES Y CONTRASEÑAS','SERVICIOS')) { $item=[Activator]::CreateInstance($radItem); $item.Text=$name; [void]$menu.Items.Add($item) }
 $child=[Activator]::CreateInstance($radItem); $child.Text='NUEVO'; $child.NavigateUrl='~/Mantenimientos/ServiciosCliente.aspx?op=nuevo'; [void]$item.Items.Add($child)
 # Comprueba también un enlace que pudiera permanecer fuera del grupo en un menú en caché.
 $orphan=[Activator]::CreateInstance($radItem); $orphan.Text='CONSULTAS'; $orphan.NavigateUrl='~/Mantenimientos/ServiciosCliente.aspx?op=consultas'; [void]$menu.Items.Add($orphan)
 [void]$hideMenu.Invoke($master,@($module))
 Check ($menu.Items.Count -eq $(if($module -eq 'COMERCIAL'){3}else{5})) ('Retirada solo en el módulo Comercial: '+$module)
 Check ($menu.Items[0].Text -eq 'VENTAS' -and $menu.Items[1].Text -eq 'CLIENTES' -and $menu.Items[2].Text -eq 'CLAVES Y CONTRASEÑAS') 'Se conservan los demás menús y credenciales'
}
foreach($relative in @('GestionTributaria/GTClientesEdicion.aspx','Mantenimientos/Clientes.aspx')) {
 $markup=[IO.File]::ReadAllText((Join-Path $comercialRoot $relative))
 $hidden=[regex]::Match($markup,'<asp:PlaceHolder ID="pnlServiciosClienteEnDesuso"[^>]*OnPreRender="OcultarServiciosClienteEnComercial"[^>]*>(.*?)</asp:PlaceHolder>',[Text.RegularExpressions.RegexOptions]::Singleline)
 Check ($hidden.Success -and $hidden.Value.Contains('ID="ddlPeriodicidad"') -and $hidden.Value.Contains('ID="cbxServicios"')) 'Formulario de servicios conservado, sin representación visible'
 Check (-not $hidden.Value.Contains('ID="ImageButton4"') -and -not $hidden.Value.Contains('ID="txtContrasena"')) 'Guardar cliente y contraseña permanecen fuera del formulario oculto'
 Check ($markup.Contains('data-commercial-section=''<%=') -and $markup.Contains('data-commercial-section="credenciales"')) 'La pestaña Servicios depende del contexto y se conserva Credenciales'
 if($relative.Contains('GTClientesEdicion')) { Check ($markup.Contains('<strong>4 <%=') -and $markup.Contains('"Credenciales" : "Servicios"')) 'La etapa de credenciales conserva su índice para el navegador de pestañas compartido' }
}
$context=New-Object Web.HttpContext((New-Object Web.HttpRequest('','http://localhost/','')),(New-Object Web.HttpResponse((New-Object IO.StringWriter))))
[Web.HttpContext]::Current=$context
$session=New-Object Web.SessionState.HttpSessionStateContainer('prueba-comercial',(New-Object Web.SessionState.SessionStateItemCollection),(New-Object Web.HttpStaticObjectsCollection),20,$true,[Web.HttpCookieMode]::UseCookies,[Web.SessionState.SessionStateMode]::InProc,$false)
[Web.SessionState.SessionStateUtility]::AddHttpSessionStateToContext($context,$session)
foreach($module in @('COMERCIAL','comercial','ANALISIS','EXPERTICIA','COBRANZA')) {
 $context.Session['modulo']=$module
 foreach($typeName in @('AspxMvc.Formulario_web1','AspxMvc.GestionTributaria.GTCLIENTESEDICION')) {
  $pageType=$assembly.GetType($typeName,$true); $page=[Activator]::CreateInstance($pageType)
  $holder=New-Object Web.UI.WebControls.PlaceHolder
  [void]$pageType.GetMethod('OcultarServiciosClienteEnComercial',$flags).Invoke($page,@($holder.psobject.BaseObject,[EventArgs]::Empty))
  Check ($holder.Visible -eq ($module -ne 'COMERCIAL')) ('Formulario de cliente conservado en otros módulos: '+$module+'/'+$typeName)
 }
}
$sales=[IO.File]::ReadAllText((Join-Path $comercialRoot 'GestionTributaria/GTVENTAS.aspx'))
$assignment=[regex]::Match($sales,'(?s)<% if \(!EsModoCotizacion\(\)\) \{ %>\s*<section class="crm-section crm-section--assignment"[^>]*style=''<%= (.*?) %>''.*?</section>\s*<% \} %>')
Check $assignment.Success 'Cotizaciones no renderiza la asignación comercial'
Check ($assignment.Value.Contains('ID="ddlServiciosPeriodicos"') -and $assignment.Value.Contains('ID="ddlEjecutivoCuenta"') -and $assignment.Value.Contains('ID="cbxVendedor2"')) 'Se conserva periodicidad y responsables en el formulario de ventas'
$expression=$assignment.Groups[1].Value
$source='using System; using System.Collections; using System.Collections.Specialized; public class ComercialRequestProbe { public NameValueCollection QueryString = new NameValueCollection(); } public class ComercialAssignmentProbe { public Hashtable Session = new Hashtable(); public ComercialRequestProbe Request = new ComercialRequestProbe(); public bool EsSolicitudRenovacion; public string Value() { return '+$expression+'; } }'
Add-Type -TypeDefinition $source
foreach($module in @('COMERCIAL','comercial','ANALISIS','COBRANZA','EXPERTICIA','CONTABILIDAD')) {
 foreach($mode in @('','VENTA','DEVOLUCIONES')) {
  $probe=New-Object ComercialAssignmentProbe; $probe.Session['modulo']=$module; $probe.Request.QueryString['modo']=$mode
  $expected=if($module -eq 'COMERCIAL' -or $mode -eq 'DEVOLUCIONES'){'display:none;'}else{''}
  Check ($probe.Value() -eq $expected) ('Visibilidad de asignación en ventas: '+$module+'/'+$mode)
 }
}
Write-Output "$checks comprobaciones de navegación/interfaz correctas. Sin peticiones ni escrituras SQL."
'@
& "$env:SystemRoot/System32/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -NonInteractive -Command $comercialChecks
if ($LASTEXITCODE -ne 0) { throw 'Fallaron las comprobaciones de Comercial.' }
if ($CompileMarkup) {
    $comercialTemp = Join-Path ([IO.Path]::GetTempPath()) ('crm_comercial_checks_' + [Guid]::NewGuid().ToString('N'))
    try {
        [void][IO.Directory]::CreateDirectory((Join-Path $comercialTemp 'bin'))
        Get-ChildItem -LiteralPath (Join-Path $comercialRoot 'bin') -Filter *.dll | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination (Join-Path $comercialTemp 'bin') }
        [IO.File]::WriteAllText((Join-Path $comercialTemp 'Web.config'), '<configuration><system.web><compilation debug="true" targetFramework="4.7.2"/><httpRuntime targetFramework="4.7.2"/><pages><controls><add tagPrefix="telerik" namespace="Telerik.Web.UI" assembly="Telerik.Web.UI"/></controls></pages></system.web></configuration>')
        foreach($relative in @('Site1.Master','GestionTributaria/GTClientesEdicion.aspx','GestionTributaria/GTVENTAS.aspx','Mantenimientos/Clientes.aspx','Controls/PeriodicidadServicioInfo.ascx')) {
            $target=Join-Path $comercialTemp $relative
            [void][IO.Directory]::CreateDirectory((Split-Path $target -Parent))
            Copy-Item -LiteralPath (Join-Path $comercialRoot $relative) -Destination $target
        }
        & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\aspnet_compiler.exe' -nologo -v /crm_comercial_checks -p $comercialTemp
        if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de las vistas de Comercial.' }
        Write-Output 'Master y vistas de Comercial compiladas en entorno aislado, sin ejecutar Page_Load ni conectar a la BD.'
    } finally {
        $resolved=[IO.Path]::GetFullPath($comercialTemp)
        if ($resolved.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()),[StringComparison]::OrdinalIgnoreCase) -and [IO.Path]::GetFileName($resolved).StartsWith('crm_comercial_checks_')) { Remove-Item -LiteralPath $resolved -Recurse -Force }
    }
}
