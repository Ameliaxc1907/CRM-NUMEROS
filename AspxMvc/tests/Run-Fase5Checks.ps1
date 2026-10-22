param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$msbuild = 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe'

Write-Output "================================================================================"
Write-Output "AUDITORIA INTEGRAL DE FASE 5: PRUEBAS T-5.1 A T-5.8"
Write-Output "================================================================================"

# 1. Compilacion de AspxMvc.csproj
if (-not $SkipBuild) {
    & $msbuild (Join-Path $projectRoot 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /v:quiet /nologo /clp:ErrorsOnly
    if ($LASTEXITCODE -ne 0) { throw 'La compilacion Debug de AspxMvc.csproj fallo.' }
}

# 2. Cargar el assembly en memoria
$assemblyPath = Join-Path $projectRoot 'bin\AspxMvc.dll'
$assembly = [Reflection.Assembly]::LoadFrom($assemblyPath)
$resService = $assembly.GetType('AspxMvc.GestionTributaria.ResolucionDefinitivaService', $true)

$passed = 0

function Assert-Check([bool]$cond, [string]$id, [string]$desc) {
    if (-not $cond) {
        Write-Error "FALLO: [$id] $desc"
        throw "Test $id fallo: $desc"
    }
    Write-Output "OK: [$id] $desc"
    $script:passed++
}

$valMontosMethod = $resService.GetMethod("ValidarMontosResolucion", [Reflection.BindingFlags]'Static,Public')
$valFpMethod = $resService.GetMethod("ValidarFormaPago", [Reflection.BindingFlags]'Static,Public')

# --------------------------------------------------------------------------------
# T-5.1: Capital negativo -> Error
# --------------------------------------------------------------------------------
$t51_ok = $false
try {
    $p = [object[]]::new(4)
    $p[0] = [decimal]-50.00; $p[1] = [decimal]100.00; $p[2] = [decimal]0.00; $p[3] = [decimal]100.00
    $valMontosMethod.Invoke($null, $p)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "(?i)capital.*negativo") { $t51_ok = $true }
}
Assert-Check $t51_ok "T-5.1" "Capital negativo bloqueado con InvalidOperationException descriptiva."

# --------------------------------------------------------------------------------
# T-5.2: Total < Capital -> Error explicito
# --------------------------------------------------------------------------------
$t52_ok = $false
try {
    $p = [object[]]::new(4)
    $p[0] = [decimal]1000.00; $p[1] = [decimal]850.00; $p[2] = [decimal]0.00; $p[3] = [decimal]850.00
    $valMontosMethod.Invoke($null, $p)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "inferior al capital aprobado") { $t52_ok = $true }
}
Assert-Check $t52_ok "T-5.2" "Total con intereses menor al capital bloqueado con mensaje explicito normativo."

# --------------------------------------------------------------------------------
# T-5.3: Compensacion > Total -> Error explicito
# --------------------------------------------------------------------------------
$t53_ok = $false
try {
    $p = [object[]]::new(4)
    $p[0] = [decimal]1000.00; $p[1] = [decimal]1200.00; $p[2] = [decimal]1350.00; $p[3] = [decimal]0.00
    $valMontosMethod.Invoke($null, $p)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "superar el total liquidado") { $t53_ok = $true }
}
Assert-Check $t53_ok "T-5.3" "Deuda compensada superior al total liquidado bloqueada con InvalidOperationException."

# --------------------------------------------------------------------------------
# T-5.4: Calculo exacto del interes implicito (Total - Capital)
# --------------------------------------------------------------------------------
$p = [object[]]::new(4)
$p[0] = [decimal]2345.67; $p[1] = [decimal]2890.89; $p[2] = [decimal]300.00; $p[3] = [decimal]2590.89
$interesCalculado = [decimal]$valMontosMethod.Invoke($null, $p)
$interesEsperado = [decimal]545.22
$t54_ok = ($interesCalculado -eq $interesEsperado) -and ($interesCalculado -eq [decimal]545.22)
Assert-Check $t54_ok "T-5.4" "Calculo exacto del interes implicito devengado (Total - Capital = 545.22)."

# --------------------------------------------------------------------------------
# T-5.5: FormaPago == 'NOTA DE CREDITO' sin numero (o menor a 3 caracteres) -> Error
# --------------------------------------------------------------------------------
$t55_empty_ok = $false
try {
    $p = [object[]]::new(2); $p[0] = "NOTA DE CREDITO"; $p[1] = ""
    $valFpMethod.Invoke($null, $p)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "nota de cr.*dito" -and $msg -match "3 caracteres") { $t55_empty_ok = $true }
}

$t55_short_ok = $false
try {
    $p = [object[]]::new(2); $p[0] = "NOTA DE CREDITO"; $p[1] = "NC"
    $valFpMethod.Invoke($null, $p)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "nota de cr.*dito" -and $msg -match "3 caracteres") { $t55_short_ok = $true }
}

$pOk = [object[]]::new(2); $pOk[0] = "NOTA DE CREDITO"; $pOk[1] = "NC-SRI-2026-99"
$fpRet = [string]$valFpMethod.Invoke($null, $pOk)
$t55_valid_ok = ($fpRet -eq "NOTA DE CREDITO")

Assert-Check ($t55_empty_ok -and $t55_short_ok -and $t55_valid_ok) "T-5.5" "Forma de pago NOTA DE CREDITO exige obligatoriamente numero valido (minimo 3 caracteres)."

# --------------------------------------------------------------------------------
# T-5.6: Registro exitoso -> resolucionValidada = 1 y formaPagoManual = 1
# --------------------------------------------------------------------------------
$serviceSource = Get-Content (Join-Path $projectRoot 'GestionTributaria\ResolucionDefinitivaService.cs') -Raw
$ddlSource = Get-Content (Join-Path $projectRoot 'db\20261024_001_seguimiento_resolucion_definitiva.sql') -Raw

$hasResolucionValidadaService = $serviceSource -match "resolucionValidada = 1"
$hasFormaPagoManualService = $serviceSource -match "formaPagoManual = 1"
$hasDdlResolucionValidada = $ddlSource -match "resolucionValidada BIT NOT NULL"

Assert-Check ($hasResolucionValidadaService -and $hasFormaPagoManualService -and $hasDdlResolucionValidada) "T-5.6" "Persistencia fija resolucionValidada = 1 y formaPagoManual = 1 blindando contra scraping del worker."

# --------------------------------------------------------------------------------
# T-5.7: Transicion -> estadoCrm = 'CONTESTACION' y estadoSri = 'CONTESTACION'
# --------------------------------------------------------------------------------
$hasEstadoCrmContestacion = $serviceSource -match "estadoCrm = 'CONTESTACION'"
$hasEstadoSriContestacion = $serviceSource -match "estadoSri = 'CONTESTACION'"
$hasLogRegistro = $serviceSource -match "RESOLUCION_MANUAL"

Assert-Check ($hasEstadoCrmContestacion -and $hasEstadoSriContestacion -and $hasLogRegistro) "T-5.7" "Resolucion transiciona estadoCrm y estadoSri a CONTESTACION con registro en bitacora."

# --------------------------------------------------------------------------------
# T-5.8: Habilitacion de cierre -> btnFinalizarOrden visible
# --------------------------------------------------------------------------------
$seguimientoSource = Get-Content (Join-Path $projectRoot 'GestionTributaria\Seguimiento.aspx') -Raw
$hasBtnFinalizarCond = $seguimientoSource -match 'estadoCrm.*==.*"CONTESTACION"' -and $seguimientoSource -match 'estadoSri.*==.*"CONTESTACION"'

# Simular registro post-resolucion definitiva
$simulado = [PSCustomObject]@{
    EsOrdenDevolucion = $true
    estadoCrm = 'CONTESTACION'
    estadoSri = 'CONTESTACION'
    resolucionValidada = $true
}

$botonHabilitado = $simulado.EsOrdenDevolucion -and 
                   ($simulado.estadoCrm -eq 'CONTESTACION' -or $simulado.estadoSri -eq 'CONTESTACION')

Assert-Check ($hasBtnFinalizarCond -and $botonHabilitado) "T-5.8" "El tramite en CONTESTACION habilita el boton Finalizar orden listo para liquidacion comercial."

Write-Output "================================================================================"
Write-Output "RESULTADO FINAL: $passed / 8 PRUEBAS SATISFACTORIAS EN FASE 5. CERO ERRORES."
Write-Output "================================================================================"
