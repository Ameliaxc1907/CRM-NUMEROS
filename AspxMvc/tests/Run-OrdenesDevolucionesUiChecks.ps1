$ErrorActionPreference = 'Stop'
$ordenesDll = Join-Path (Split-Path $PSScriptRoot -Parent) 'bin/AspxMvc.dll'
$ordenesUi = '$ordenesDll = ''' + $ordenesDll.Replace("'", "''") + "'`n" + @'
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Web,System.Data
$assembly = [Reflection.Assembly]::LoadFrom($ordenesDll)
$controlType = $assembly.GetType('AspxMvc.GestionTributaria.OrdenesDevolucionesGestion',$true)
$flags = [Reflection.BindingFlags]'Instance,NonPublic'
$configurar = $controlType.GetMethod('ConfigurarAcciones',$flags)
$checks = 0
function Check($ok,$mensaje) { if (-not $ok) { throw $mensaje }; $script:checks++ }
$ventasType=$assembly.GetType('AspxMvc.GTVENTAS',$true)
$comprobanteRule=$ventasType.GetMethod('RequiereComprobanteVenta',[Reflection.BindingFlags]'Static,NonPublic')
foreach($devoluciones in @($false,$true)) {
    foreach($cotizacion in @($false,$true)) {
        foreach($condicion in @('1','2','3','')) {
            $esperado=-not $devoluciones -and -not $cotizacion -and $condicion -in @('1','2')
            Check ([bool]$comprobanteRule.Invoke($null,@($devoluciones,$cotizacion,$condicion)) -eq $esperado) 'Banco/comprobante opcionales solo en Venta Devoluciones; otras ventas conservan su validación'
        }
    }
}
$tabla = New-Object Data.DataTable
foreach ($col in @('Etapa','Servicio','condicionesPago','EstadoPago')) { [void]$tabla.Columns.Add($col,[string]) }
[void]$tabla.Columns.Add('Grupo',[int])
[void]$tabla.Columns.Add('ClienteId',[int]); [void]$tabla.Columns.Add('Proceso',[string])
foreach ($col in @('TotalVenta','PagoRegistrado','ValorServicioPropuesto')) { [void]$tabla.Columns.Add($col,[decimal]) }
$fila = $tabla.NewRow()
$fila.Servicio = 'DEVOLUCION IVA TERCERA EDAD'; $fila.condicionesPago = 'SIN ANTICIPO'; $fila.TotalVenta = 57.50; $fila.ValorServicioPropuesto = 57.50
$fila.ClienteId=5411; $fila.Proceso='PRUEBA 1 & 2'
foreach ($caso in @(
    @('ANALISIS','EN_ANALISIS',2,0,'PENDIENTE',$false,$true,$false,$false,$false,$false),
    @('DEVUELTAS','PENDIENTE_ACEPTACION',2,0,'PENDIENTE',$true,$false,$false,$false,$false,$false),
    @('DEVUELTAS','ACEPTADA',2,20,'PENDIENTE',$true,$false,$true,$true,$false,$false),
    @('DEVUELTAS','ACEPTADA',1,0,'PENDIENTE',$true,$false,$true,$true,$false,$true),
    @('COBRANZA','EN_COBRANZA',2,20,'PENDIENTE',$false,$false,$false,$true,$false,$false),
    @('COBRANZA','EN_COBRANZA',2,20,'PAGADA',$false,$false,$false,$true,$false,$false),
    @('COBRANZA','EN_COBRANZA',2,57.50,'PENDIENTE',$false,$false,$false,$true,$false,$true),
    @('COBRANZA','EN_COBRANZA',2,57.50,'PAGADA',$false,$false,$false,$true,$false,$false,75),
    @('COBRANZA','EN_COBRANZA',2,57.50,'PAGADA',$false,$false,$false,$true,$false,$true),
    @('COBRANZA','EN_COBRANZA',1,0,'PENDIENTE',$false,$false,$false,$true,$false,$true),
    @('ACEPTADAS','ORDENES_ACEPTADAS',2,57.50,'PAGADA',$false,$false,$false,$false,$true,$false),
    @('ACEPTADAS','ORDENES_ACEPTADAS',2,0,'PAGADA',$false,$false,$true,$false,$true,$false,57.50,$false),
    @('ACEPTADAS','ORDENES_ACEPTADAS',1,0,'PENDIENTE',$false,$false,$false,$false,$true,$true)
)) {
    $control = [Activator]::CreateInstance($controlType)
    $modal = New-Object Web.UI.WebControls.Panel
    $modal.Visible = $false; $control.Controls.Add($modal)
    foreach ($nombre in @('pnlImporte','pnlPreanalisis','pnlDecision','pnlTramite','pnlDestino','btnGuardar','btnDevolver','btnCobranza','btnAnalisis','btnSeguimiento','lnkCartera','ddlDestino')) {
        $field = $controlType.GetField($nombre,$flags)
        $hijo = [Activator]::CreateInstance($field.FieldType); $hijo.ID=$nombre
        $modal.Controls.Add($hijo); $field.SetValue($control,$hijo)
    }
    $control.Bandeja=$caso[0]; $fila.Etapa=$caso[1]; $fila.Grupo=$caso[2]; $fila.PagoRegistrado=$caso[3]; $fila.EstadoPago=$caso[4]
    $fila.ValorServicioPropuesto=if($caso.Count -gt 11) { $caso[11] } else { 57.50 }
    [void]$configurar.Invoke($control,@($fila))
    $modal.Visible=$true
    $nombres=@('btnGuardar','btnDevolver','btnCobranza','btnAnalisis','btnSeguimiento')
    for($i=0;$i -lt $nombres.Count;$i++) { Check ($controlType.GetField($nombres[$i],$flags).GetValue($control).Visible -eq $caso[$i+5]) ("Botón " + $nombres[$i] + ' en ' + $caso[0]) }
    Check ($controlType.GetField('btnAnalisis',$flags).GetValue($control).Enabled -eq $caso[10]) 'Habilitación por pago confirmado/grupo'
    $seguimientoHabilitado=if($caso.Count -gt 12) { $caso[12] } else { $true }
    Check ($controlType.GetField('btnSeguimiento',$flags).GetValue($control).Enabled -eq $seguimientoHabilitado) 'Bloqueo de Seguimiento sin pago y retorno a Cobranza'
    Check ($controlType.GetField('pnlDestino',$flags).GetValue($control).Visible -eq ($caso[0] -eq 'ANALISIS')) 'Destino disponible al abrir preanálisis'
    if($caso[0] -eq 'ANALISIS') { $controlPreanalisis=$control }
    $enlace=$controlType.GetField('lnkCartera',$flags).GetValue($control)
    $esperaEnlace=$caso[0] -eq 'COBRANZA' -and $caso[2] -eq 2 -and $caso[3] -lt 57.50
    Check ($enlace.Visible -eq $esperaEnlace) 'Registro directo únicamente cuando corresponde cobrar'
    if($enlace.Visible) {
        $parametros=[Web.HttpUtility]::ParseQueryString(($enlace.NavigateUrl -split '\?',2)[1])
        Check ($enlace.NavigateUrl.StartsWith('~/GestionTributaria/Cobranza/RegistroPago.aspx?') -and $parametros['idCli'] -eq '5411' -and $parametros['proceso'] -eq $fila.Proceso) 'Cliente y proceso precargados sin perder caracteres especiales'
    }
}
$page=New-Object Web.UI.Page; $page.Controls.Add($controlPreanalisis)
$destino=$controlType.GetField('ddlDestino',$flags).GetValue($controlPreanalisis)
$destino.Items.Add((New-Object Web.UI.WebControls.ListItem('Seleccione','')))
$destino.Items.Add((New-Object Web.UI.WebControls.ListItem('Comercial','COMERCIAL')))
$preRender=$controlType.GetMethod('OnPreRender',$flags)
[void]$preRender.Invoke($controlPreanalisis,@([EventArgs]::Empty))
$botonDestino=$controlType.GetField('btnDevolver',$flags).GetValue($controlPreanalisis)
Check ($botonDestino.Style['display'] -eq 'none') 'Botón de envío oculto hasta seleccionar destino'
$destino.SelectedValue='COMERCIAL'
[void]$preRender.Invoke($controlPreanalisis,@([EventArgs]::Empty))
Check ($botonDestino.Style['display'] -eq '' -and $destino.Attributes['onchange'].Contains($botonDestino.ClientID)) 'Botón disponible después de elegir destino'
$avisos = $assembly.GetType('AspxMvc.GestionTributaria.AvisosRevisionService',$true)
$ruta = $avisos.GetMethod('RutaGestion',[Reflection.BindingFlags]'Static,NonPublic')
foreach($caso in @(
    @(3,3,$true,'PENDIENTE_ACEPTACION','DEVOLUCION IVA TERCERA EDAD','~/GestionTributaria/OrdenesDevueltas.aspx?area=SERVICIO_CLIENTE'),
    @(7,7,$true,'RECHAZADA','DEVOLUCION IVA TERCERA EDAD','~/GestionTributaria/OrdenesDevueltas.aspx?area=COMERCIAL'),
    @(6,6,$true,'EN_ANALISIS','DEVOLUCION IVA TERCERA EDAD','~/GestionTributaria/TramitesAnalisis.aspx'),
    @(6,6,$true,'ORDENES_ACEPTADAS','DEVOLUCION IVA TERCERA EDAD','~/GestionTributaria/OrdenesDevueltas.aspx?bandeja=ACEPTADAS&area=ANALISIS'),
    @(11,11,$true,'EN_COBRANZA','DEVOLUCION IVA TERCERA EDAD','~/GestionTributaria/Cobranza/GestionCartera.aspx'),
    @(3,10,$false,'','FIRMA ELECTRONICA','~/GestionTributaria/firmaelectronica.aspx?servicio=2119'),
    @(3,10,$false,'','FACTURACION ELECTRONICA','~/GestionTributaria/FacturacionElectronica.aspx?servicio=2119'),
    @(3,3,$false,'','OTRO SERVICIO','~/GestionTributaria/PrincipalFlujo.aspx?devueltos=1&servicio=2119&gestiones=SERVICIO_CLIENTE'),
    @(6,6,$true,'','DEVOLUCION IVA TERCERA EDAD','~/GestionTributaria/ordenesdevoluciones.aspx?venta=2119')
)) {
    $argsRuta=@([int]$caso[0],[int]$caso[1],[bool]$caso[2],[string]$caso[3],[string]$caso[4],[int]2119)
    Check ($ruta.Invoke($null,$argsRuta) -eq $caso[5]) ('Destino de alerta: ' + $caso[5])
}
$mensajeControl=[Activator]::CreateInstance($controlType)
foreach($nombre in @('lblMensaje','lblMensajeModal')) { $controlType.GetField($nombre,$flags).SetValue($mensajeControl,(New-Object Web.UI.WebControls.Label)) }
[void]$controlType.GetMethod('Mensaje',$flags).Invoke($mensajeControl,@('<error>Seleccione el departamento</error>'))
Check ($controlType.GetField('lblMensajeModal',$flags).GetValue($mensajeControl).Text -eq '&lt;error&gt;Seleccione el departamento&lt;/error&gt;') 'Error visible en el popup y codificado'
Write-Output "$checks comprobaciones UI/rutas correctas. Sin conexiones ni escrituras SQL."
'@
# Los controles Web Forms se prueban en su runtime .NET Framework, sin cambiar políticas de ejecución.
& "$env:SystemRoot/System32/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -NonInteractive -Command $ordenesUi
if ($LASTEXITCODE -ne 0) { throw 'Fallaron las comprobaciones UI/rutas.' }
