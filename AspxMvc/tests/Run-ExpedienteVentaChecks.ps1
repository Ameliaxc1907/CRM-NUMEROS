# Ejecutar con Windows PowerShell despues de compilar AspxMvc. No conecta a SQL ni al SRI.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Web,System.Data
$projectRoot = Split-Path $PSScriptRoot -Parent
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $projectRoot 'bin\AspxMvc.dll'))
$staticFlags = [Reflection.BindingFlags]'Static,NonPublic'
$instanceFlags = [Reflection.BindingFlags]'Instance,NonPublic'
$serviceType = $assembly.GetType('AspxMvc.GestionTributaria.OrdenesDevolucionesGestionService', $true)
$accessType = $serviceType.GetNestedType('AccesoDocumental', [Reflection.BindingFlags]::NonPublic)
$validateAccess = $serviceType.GetMethod('ValidarAccesoDocumental', $staticFlags)
$checks = 0

function Check([bool]$ok, [string]$message) {
    if (-not $ok) { throw $message }
    $script:checks++
}

function Check-Access($access, [int]$userId, [int]$profile, [bool]$assigned, [bool]$expected, [string]$message, [bool]$requiredUpload = $false) {
    $allowed = $false
    try {
        [void]$validateAccess.Invoke($null, @($access, $userId, $profile, $true, $assigned, $requiredUpload))
        $allowed = $true
    } catch {
        if ($_.Exception.GetBaseException() -isnot [InvalidOperationException]) { throw }
    }
    Check ($allowed -eq $expected) $message
}

$access = [Activator]::CreateInstance($accessType)
$access.OrdenId = 10; $access.VentaId = 20; $access.CreadoPor = 42
$access.ServicioId = 68; $access.Servicio = 'RECLAMO DE RENTA NATURALES'

# La carga inicial no depende de una gestion de bandeja todavia inexistente.
foreach ($state in @('PREANALISIS','PROCESAR')) {
    $access.Estado = $state
    foreach ($profile in @(1,2,3,4,7,10,13)) {
        Check-Access $access 42 $profile $false $true "El creador autorizado carga el expediente inicial en $state."
    }
    foreach ($profile in @(0,5,8,14)) {
        Check-Access $access 42 $profile $false $false 'La identidad o perfil ajeno a la carga inicial sigue bloqueado.'
    }
    foreach ($profile in @(2,3,4,10)) {
        Check-Access $access 99 $profile $false $false 'Otro usuario no puede cargar documentos en una orden inicial ajena.'
    }
    foreach ($profile in @(1,7,13)) {
        Check-Access $access 99 $profile $false $true 'Administracion conserva su acceso a la orden inicial.'
    }
    Check-Access $access 0 1 $false $false 'Se exige identidad incluso para Administracion.'
}

# Tras el envio, se conserva la autorizacion por departamento y responsable.
$access.Estado = 'PROCESAR'; $access.Departamento = 'COMERCIAL'; $access.Etapa = 'PENDIENTE_ACEPTACION'
Check-Access $access 42 2 $true $true 'Comercial asignado puede consultar/gestionar el expediente de aceptacion.'
Check-Access $access 42 2 $false $false 'Ser creador no omite la asignacion una vez enviada la orden.'
$access.Departamento = 'SERVICIO_CLIENTE'
Check-Access $access 42 5 $true $true 'Servicio al Cliente asignado conserva acceso al expediente.'
$access.Departamento = 'ANALISIS'; $access.Etapa = 'ORDENES_ACEPTADAS'; $access.asignacionUsuario = 42
Check-Access $access 42 10 $false $true 'El analista asignado accede antes de ingresar el tramite SRI.'
Check-Access $access 99 10 $false $false 'Otro analista no puede gestionar el expediente asignado.'
foreach ($state in @('CANCELAR','FINALIZADO')) {
    $access.Estado = $state
    Check-Access $access 42 1 $false $false 'No se modifican expedientes de ordenes canceladas o finalizadas.'
}
$access.Estado = 'PROCESAR'; $access.Etapa = 'EN_SEGUIMIENTO'
Check-Access $access 42 1 $false $false 'Seguimiento conserva el bloqueo de modificacion del expediente.'
$access.Etapa = 'ORDENES_ACEPTADAS'; $access.ServicioId = 55
Check-Access $access 42 1 $false $false 'Se rechazan servicios ajenos al flujo de devoluciones.'

# La venta definitiva de Renta conserva los permisos administrativos para cargar sus dos PDF obligatorios.
foreach ($service in @(@(68, 'RECLAMO DE RENTA EMPRESAS'), @(69, 'RECLAMO DE RENTA NATURALES'))) {
    $access.ServicioId = $service[0]; $access.Servicio = $service[1]
    $access.Estado = 'PREANALISIS'; $access.Etapa = 'ACEPTADA'; $access.Aceptacion = 'ACEPTADA'
    foreach ($department in @('COMERCIAL','SERVICIO_CLIENTE')) {
        $access.Departamento = $department
        foreach ($profile in @(1,7,13)) {
            Check-Access $access 99 $profile $false $true 'El perfil administrativo puede cargar los PDF de la venta definitiva.' $true
            Check-Access $access 99 $profile $false $false 'La autorizacion solo se aplica a la carga de PDF obligatorios.'
        }
        $departmentProfile = if ($department -eq 'COMERCIAL') { 2 } else { 5 }
        Check-Access $access 42 $departmentProfile $true $true 'El responsable de la bandeja puede cargar los PDF.' $true
        Check-Access $access 99 $departmentProfile $false $false 'Un usuario sin asignacion sigue bloqueado.' $true
        Check-Access $access 99 0 $false $false 'Un perfil inactivo sigue bloqueado.' $true
        Check-Access $access 0 1 $false $false 'La carga requiere un usuario identificado.' $true
    }
    $access.Aceptacion = 'PENDIENTE'
    Check-Access $access 99 1 $false $false 'La carga administrativa exige la aceptacion del cliente.' $true
    $access.Aceptacion = 'ACEPTADA'; $access.Estado = 'PROCESAR'
    Check-Access $access 99 1 $false $false 'La excepcion termina al avanzar la orden.' $true
}

# Se prueba la visibilidad real de controles WebForms, con el modal inicialmente cerrado.
$controlType = $assembly.GetType('AspxMvc.GestionTributaria.OrdenesDevolucionesGestion', $true)
$configure = $controlType.GetMethod('ConfigurarAcciones', $instanceFlags)
$table = New-Object Data.DataTable
foreach ($column in @('Etapa','Servicio','condicionesPago','Proceso','Periodo')) { [void]$table.Columns.Add($column, [string]) }
foreach ($column in @('Grupo','ClienteId','TramiteLiquidacionId')) { [void]$table.Columns.Add($column, [int]) }
foreach ($column in @('TotalVenta','PagoRegistrado','ValorServicioPropuesto')) { [void]$table.Columns.Add($column, [decimal]) }
$row = $table.NewRow()
$row.Grupo = 2; $row.ClienteId = 100; $row.TotalVenta = 100; $row.PagoRegistrado = 0
$row.ValorServicioPropuesto = 100; $row.condicionesPago = 'SIN ANTICIPO'; $row.Proceso = 'EXP-PRUEBA'
foreach ($service in @('RECLAMO DE RENTA NATURALES','RECLAMO DE RENTA EMPRESAS','DEVOLUCION IVA TERCERA EDAD')) {
    $row.Servicio = $service
    foreach ($case in @(
        @('ANALISIS','PREANALISIS',$true),
        @('ANALISIS','EN_ANALISIS',$true),
        @('DEVUELTAS','PENDIENTE_ACEPTACION',$true),
        @('DEVUELTAS','ACEPTADA',$true),
        @('ACEPTADAS','ORDENES_ACEPTADAS',$true),
        @('ACEPTADAS','EN_SEGUIMIENTO',$false),
        @('COBRANZA','EN_COBRANZA',$false)
    )) {
        $control = [Activator]::CreateInstance($controlType)
        $modal = New-Object Web.UI.WebControls.Panel
        $modal.Visible = $false; $control.Controls.Add($modal)
        foreach ($field in $controlType.GetFields($instanceFlags)) {
            if ($field.DeclaringType -ne $controlType -or -not [Web.UI.Control].IsAssignableFrom($field.FieldType)) { continue }
            $child = if ($field.Name -eq 'pnlModal') { $modal } else { [Activator]::CreateInstance($field.FieldType) }
            $child.ID = $field.Name
            if ($child -ne $modal) { $modal.Controls.Add($child) }
            $field.SetValue($control, $child)
        }
        $control.Bandeja = $case[0]; $control.Area = 'ANALISIS'; $row.Etapa = $case[1]
        [void]$configure.Invoke($control, @($row))
        $modal.Visible = $true
        $expected = [bool]$case[2] -and $service.StartsWith('RECLAMO DE RENTA')
        $panel = $controlType.GetField('pnlExpediente', $instanceFlags).GetValue($control)
        Check ($panel.Visible -eq $expected) "Visibilidad del expediente: $service / $($case[0]) / $($case[1])."
        $tramite = $controlType.GetField('pnlTramite', $instanceFlags).GetValue($control)
        Check ($tramite.Visible -eq ($case[0] -eq 'ACEPTADAS' -and $case[1] -ne 'EN_SEGUIMIENTO')) 'Se conserva el formulario de ingreso del tramite SRI.'
    }
}

Write-Output "$checks comprobaciones de carga inicial, permisos y continuidad del expediente correctas. Sin escrituras SQL ni SRI."
