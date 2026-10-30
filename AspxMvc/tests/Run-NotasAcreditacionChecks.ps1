param([string]$ProjectRoot = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -eq 'Core') {
    & "$env:SystemRoot/System32/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $PSCommandPath -ProjectRoot $ProjectRoot
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las pruebas de acreditacion en Notas y Liquidaciones.' }
    return
}
Add-Type -AssemblyName System.Web.Extensions
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $ProjectRoot 'bin/AspxMvc.dll'))
$service = $assembly.GetType('AspxMvc.GestionTributaria.NotasNegociacionesService', $true)
$dto = New-Object 'AspxMvc.GestionTributaria.NotasNegociacionesService+NotaNegociacionDto'
$recalcular = $service.GetMethod('CalcularCampos', [Reflection.BindingFlags]'Public,Static')
$checks = 0
function Check($ok, $mensaje) { if (-not $ok) { throw $mensaje }; $script:checks++ }
$dto.FormaPago = 'NOTA DE CREDITO'
$dto.EstadoCrm = 'EN_NEGOCIACION'
$dto.TotalConIntereses = 433.49
$dto.FechaAcreditacionFinal = [datetime]'2026-10-04'
$recalcular.Invoke($null, [object[]]@($dto.PSObject.BaseObject))
Check ($dto.Estado -eq 'PENDIENTE') 'La fecha de emision no finaliza una negociacion sin pagos.'
$dto.TotalConIntereses = 0
$recalcular.Invoke($null, [object[]]@($dto.PSObject.BaseObject))
Check ($dto.Estado -eq 'PENDIENTE') 'Fecha y saldo cero sin pagos tampoco simulan cierre.'
$dto.TotalConIntereses = 433.49
$dto.Pago1Realizado = 433.49
$recalcular.Invoke($null, [object[]]@($dto.PSObject.BaseObject))
Check ($dto.Estado -eq 'F') 'Conserva el reconocimiento de pagos completos.'
$dto.Pago1Realizado = 0
$dto.EstadoCrm = 'FINALIZADO'
$recalcular.Invoke($null, [object[]]@($dto.PSObject.BaseObject))
Check ($dto.Estado -eq 'F') 'Conserva un cierre administrativo explicito.'
$rule = $service.GetMethod('EsNegociacionFinalizada', [Reflection.BindingFlags]'NonPublic,Static')
Check (-not $rule.Invoke($null, [object[]]@('EN_NEGOCIACION',[decimal]433.49,[decimal]0))) 'La bandeja usa el mismo criterio que el detalle.'
Check ([bool]$rule.Invoke($null, [object[]]@('FINALIZADO',[decimal]433.49,[decimal]0))) 'La bandeja conserva los cierres manuales.'
$dto.EstadoCrm = 'EN_NEGOCIACION'
$dto.FechaLiquidacion = [datetime]'2026-10-30'
$recalcular.Invoke($null, [object[]]@($dto.PSObject.BaseObject))
Check ($dto.FechaAcreditacionFinal -eq [datetime]'2026-10-04') 'Los calculos de Bolsa conservan la acreditacion de Seguimiento.'
Check ($dto.FechaLiquidacion -eq [datetime]'2026-10-30') 'La fecha de Bolsa mantiene su significado para los calculos.'
$serializar = $service.GetMethod('SerializarMetaNegociacion', [Reflection.BindingFlags]'NonPublic,Static')
$meta = $serializar.Invoke($null, [object[]]@($dto.PSObject.BaseObject))
$restaurado = New-Object 'AspxMvc.GestionTributaria.NotasNegociacionesService+NotaNegociacionDto'
$restaurado.FechaAcreditacionFinal = [datetime]'2026-10-04'
$aplicar = $service.GetMethod('AplicarMetaNegociacion', [Reflection.BindingFlags]'NonPublic,Static')
$aplicar.Invoke($null, [object[]]@($restaurado.PSObject.BaseObject,$meta))
Check ($restaurado.FechaAcreditacionFinal -eq [datetime]'2026-10-04') 'Recargar una negociacion guardada conserva la acreditacion del tramite.'
Check ($restaurado.FechaLiquidacion -eq [datetime]'2026-10-30') 'Recargar una negociacion conserva los datos de Bolsa existentes.'
$restaurado.FechaAcreditacionFinal = $null
$aplicar.Invoke($null, [object[]]@($restaurado.PSObject.BaseObject,$meta))
$recalcular.Invoke($null, [object[]]@($restaurado.PSObject.BaseObject))
Check ($null -eq $restaurado.FechaAcreditacionFinal) 'Una fecha de Bolsa no simula una acreditacion ausente.'
Write-Output "$checks comprobaciones de acreditacion y cierre manual correctas. Sin SQL ni SRI."
