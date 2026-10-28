param([string]$ProjectRoot = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -eq 'Core') {
    & "$env:SystemRoot/System32/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $PSCommandPath -ProjectRoot $ProjectRoot
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las pruebas del endoso en Notas y Negociaciones.' }
    return
}
Add-Type -AssemblyName System.Web.Extensions
$assembly = [Reflection.Assembly]::LoadFrom((Join-Path $ProjectRoot 'bin/AspxMvc.dll'))
$service = $assembly.GetType('AspxMvc.GestionTributaria.NotasNegociacionesService', $true)
$flags = [Reflection.BindingFlags]'NonPublic,Static'
$validar = $service.GetMethod('ValidarEndosoWorker', $flags)
$checks = 0
function Check($ok, $mensaje) {
    if (-not $ok) { throw $mensaje }
    $script:checks++
}
function Evidencia($tramite = '123456789', $resolucion = 'RDEV123', $beneficiario = '1793225825001', $codigo = '47139573') {
    return (@{
        Tramite = $tramite
        Resolucion = $resolucion
        Resultado = @{ Endoso = @{ CodigoEmision = '47133131'; Codigo = $codigo; Beneficiario = $beneficiario; Valor = 1283.72 } }
    } | ConvertTo-Json -Depth 5 -Compress)
}
function Validar($json, $codigo = '47139573', $formaPago = 'NOTA DE CREDITO') {
    return $validar.Invoke($null, [object[]]@($codigo, $json, '123456789', 'RDEV123', $formaPago))
}
$json = Evidencia
Check ((Validar $json) -eq '47139573') 'El código confirmado del worker se recupera para el trámite y resolución actuales.'
Check ((Validar (Evidencia -tramite '987654321')) -eq '') 'No muestra un endoso de otro trámite.'
Check ((Validar (Evidencia -resolucion 'RDEV999')) -eq '') 'No muestra un endoso de una resolución anterior.'
Check ((Validar (Evidencia -beneficiario '1790000000001')) -eq '') 'Solo admite el beneficiario NÚMEROS.'
Check ((Validar (Evidencia -codigo '47139574')) -eq '') 'La evidencia debe coincidir con el código guardado.'
Check ((Validar $json -formaPago 'BANCO') -eq '') 'No muestra un código automático para pago bancario.'
Check ((Validar $json -codigo ([DBNull]::Value)) -eq '') 'Un código ausente conserva el campo vacío.'
Check ((Validar ([DBNull]::Value)) -eq '') 'Una evidencia ausente conserva el campo vacío.'
Check ((Validar '{json incorrecto') -eq '') 'Los metadatos dañados no rompen la grilla.'
Check ((Validar 'null') -eq '') 'Rechaza una evidencia nula.'
Check ((Validar '{"Tramite":"123456789","Resolucion":"RDEV123","Resultado":{"Endoso":null}}') -eq '') 'Un resultado pendiente no se muestra como confirmado.'
Check ((Validar '{"Tramite":"123456789","Resolucion":"RDEV123"}') -eq '') 'Una evidencia incompleta no asigna un código.'
$dto = New-Object 'AspxMvc.GestionTributaria.NotasNegociacionesService+NotaNegociacionDto'
$dto.CodigoEndoso = Validar $json
$aplicarMeta = $service.GetMethod('AplicarMetaNegociacion', $flags)
$aplicarMeta.Invoke($null, [object[]]@($dto.PSObject.BaseObject, '{"CodigoEndoso":"MANUAL-123"}'))
Check ($dto.CodigoEndoso -eq 'MANUAL-123') 'El código manual conserva prioridad al abrir Gestionar.'
Write-Output "$checks comprobaciones del endoso interno en Notas y Negociaciones correctas. Sin SQL ni SRI."
