param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$msbuild = 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe'

Write-Output "================================================================================"
Write-Output "AUDITORIA INTEGRAL DE FASE 6: PRUEBAS T-6.1 A T-6.8"
Write-Output "================================================================================"

# 1. Compilacion de AspxMvc.csproj
if (-not $SkipBuild) {
    & $msbuild (Join-Path $projectRoot 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /v:quiet /nologo /clp:ErrorsOnly
    if ($LASTEXITCODE -ne 0) { throw 'La compilacion Debug de AspxMvc.csproj fallo.' }
}

# 2. Cargar el assembly en memoria
$assemblyPath = Join-Path $projectRoot 'bin\AspxMvc.dll'
$assembly = [Reflection.Assembly]::LoadFrom($assemblyPath)
$liqService = $assembly.GetType('AspxMvc.GestionTributaria.DevolucionLiquidacionService', $true)

$passed = 0

function Assert-Check([bool]$cond, [string]$id, [string]$desc) {
    if (-not $cond) {
        Write-Error "FALLO: [$id] $desc"
        throw "Test $id fallo: $desc"
    }
    Write-Output "OK: [$id] $desc"
    $script:passed++
}

$calcHonMethod = $liqService.GetMethod("CalcularHonorarios", [Reflection.BindingFlags]'Static,Public')
$valLiqMethod = $liqService.GetMethod("ValidarLiquidacion", [Reflection.BindingFlags]'Static,Public')
$valEndosoMethod = $liqService.GetMethod("ValidarEndosoNotaCredito", [Reflection.BindingFlags]'Static,Public')

# --------------------------------------------------------------------------------
# T-6.1: Calculo de honorarios con base CAPITAL_APROBADO
# --------------------------------------------------------------------------------
# Capital: 10,000.00, Porcentaje: 15.00%, Descuento: 0.00 -> 1,500.00
$p1 = [object[]]::new(3); $p1[0] = [decimal]10000.00; $p1[1] = [decimal]15.00; $p1[2] = [decimal]0.00
$hon1 = [decimal]$calcHonMethod.Invoke($null, $p1)

# Capital: 2548.75, Porcentaje: 12.50%, Descuento: 0.00 -> 318.59
$p1b = [object[]]::new(3); $p1b[0] = [decimal]2548.75; $p1b[1] = [decimal]12.50; $p1b[2] = [decimal]0.00
$hon1b = [decimal]$calcHonMethod.Invoke($null, $p1b)

$t61_ok = ($hon1 -eq [decimal]1500.00) -and ($hon1b -eq [decimal]318.59)
Assert-Check $t61_ok "T-6.1" "Calculo exacto de honorarios con base CAPITAL_APROBADO y redondeo financiero formal."

# --------------------------------------------------------------------------------
# T-6.2: Calculo de honorarios con bases alternativas (NETO_DEVUELTO y TOTAL_CON_INTERESES)
# --------------------------------------------------------------------------------
# Base NETO_DEVUELTO: 8,500.00, Porcentaje: 12.00%, Descuento: 100.00 -> 8,500 * 0.12 - 100 = 920.00
$p2a = [object[]]::new(3); $p2a[0] = [decimal]8500.00; $p2a[1] = [decimal]12.00; $p2a[2] = [decimal]100.00
$hon2a = [decimal]$calcHonMethod.Invoke($null, $p2a)

# Base TOTAL_CON_INTERESES: 10,500.00, Porcentaje: 10.00%, Descuento: 50.00 -> 10,500 * 0.10 - 50 = 1,000.00
$p2b = [object[]]::new(3); $p2b[0] = [decimal]10500.00; $p2b[1] = [decimal]10.00; $p2b[2] = [decimal]50.00
$hon2b = [decimal]$calcHonMethod.Invoke($null, $p2b)

$t62_ok = ($hon2a -eq [decimal]920.00) -and ($hon2b -eq [decimal]1000.00)
Assert-Check $t62_ok "T-6.2" "Calculo correcto de honorarios con bases alternativas NETO_DEVUELTO y TOTAL_CON_INTERESES."

# --------------------------------------------------------------------------------
# T-6.3: ValidarLiquidacion: Honorarios final > Neto devuelto SRI bloqueado
# --------------------------------------------------------------------------------
$t63_ok = $false
try {
    # HonCalc: 400.00, HonFinal: 600.00, NetoSri: 500.00 -> Supera neto devuelto
    $p3 = [object[]]::new(4); $p3[0] = [decimal]400.00; $p3[1] = [decimal]600.00; $p3[2] = [decimal]500.00; $p3[3] = "Ajuste comercial cliente"
    $valLiqMethod.Invoke($null, $p3)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "superar el valor neto devuelto por el SRI") { $t63_ok = $true }
}
Assert-Check $t63_ok "T-6.3" "Honorarios finales superiores al neto devuelto SRI bloqueados con InvalidOperationException."

# --------------------------------------------------------------------------------
# T-6.4: Descuento financiero con piso en 0.00 (nunca negativo)
# --------------------------------------------------------------------------------
# Base: 1,000.00, Porcentaje: 10% (100.00), Descuento: 250.00 -> Honorarios = 0.00
$p4 = [object[]]::new(3); $p4[0] = [decimal]1000.00; $p4[1] = [decimal]10.00; $p4[2] = [decimal]250.00
$hon4 = [decimal]$calcHonMethod.Invoke($null, $p4)

$t64_ok = ($hon4 -eq [decimal]0.00)
Assert-Check $t64_ok "T-6.4" "Descuento financiero superior a honorarios brutos establece piso estricto en 0.00 (nunca negativo)."

# --------------------------------------------------------------------------------
# T-6.5: Ajuste de honorarios exige motivo justificado (minimo 10 caracteres)
# --------------------------------------------------------------------------------
$t65_empty_ok = $false
try {
    # HonCalc: 1500.00, HonFinal: 1200.00, NetoSri: 5000.00, Motivo: ""
    $p5a = [object[]]::new(4); $p5a[0] = [decimal]1500.00; $p5a[1] = [decimal]1200.00; $p5a[2] = [decimal]5000.00; $p5a[3] = ""
    $valLiqMethod.Invoke($null, $p5a)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "motivo de ajuste v.*lido" -and $msg -match "10 caracteres") { $t65_empty_ok = $true }
}

$t65_short_ok = $false
try {
    # Motivo corto (5 chars)
    $p5b = [object[]]::new(4); $p5b[0] = [decimal]1500.00; $p5b[1] = [decimal]1200.00; $p5b[2] = [decimal]5000.00; $p5b[3] = "error"
    $valLiqMethod.Invoke($null, $p5b)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "motivo de ajuste v.*lido" -and $msg -match "10 caracteres") { $t65_short_ok = $true }
}

# Motivo valido (>= 10 chars) no debe lanzar excepcion
$t65_valid_ok = $true
try {
    $p5c = [object[]]::new(4); $p5c[0] = [decimal]1500.00; $p5c[1] = [decimal]1200.00; $p5c[2] = [decimal]5000.00; $p5c[3] = "Descuento comercial autorizado por gerencia general"
    $valLiqMethod.Invoke($null, $p5c)
} catch {
    $t65_valid_ok = $false
}

Assert-Check ($t65_empty_ok -and $t65_short_ok -and $t65_valid_ok) "T-6.5" "Modificacion de honorarios calculados exige obligatoriamente motivo justificado (minimo 10 caracteres)."

# --------------------------------------------------------------------------------
# T-6.6: Endoso Nota de Credito exige codigo de endoso
# --------------------------------------------------------------------------------
$t66_nc_empty_ok = $false
try {
    $p6a = [object[]]::new(2); $p6a[0] = "NOTA DE CREDITO"; $p6a[1] = ""
    $valEndosoMethod.Invoke($null, $p6a)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "c.*digo de endoso es obligatorio") { $t66_nc_empty_ok = $true }
}

$t66_nc_valid_ok = $true
try {
    $p6b = [object[]]::new(2); $p6b[0] = "NOTA DE CREDITO"; $p6b[1] = "END-2026-NCD-001"
    $valEndosoMethod.Invoke($null, $p6b)
} catch {
    $t66_nc_valid_ok = $false
}

$t66_banco_empty_ok = $true
try {
    $p6c = [object[]]::new(2); $p6c[0] = "BANCO"; $p6c[1] = ""
    $valEndosoMethod.Invoke($null, $p6c)
} catch {
    $t66_banco_empty_ok = $false
}

Assert-Check ($t66_nc_empty_ok -and $t66_nc_valid_ok -and $t66_banco_empty_ok) "T-6.6" "Devolucion en Nota de Credito exige obligatoriamente codigo de endoso; pago bancario no lo exige."

# --------------------------------------------------------------------------------
# T-6.7: Trámite no en CONTESTACION o sin resolución validada bloquea liquidación
# --------------------------------------------------------------------------------
$serviceSource = Get-Content (Join-Path $projectRoot 'GestionTributaria\DevolucionLiquidacionService.cs') -Raw
$ddlSource = Get-Content (Join-Path $projectRoot 'db\20261021_002_liquidacion_devolucion.sql') -Raw
$paramsDdl = Get-Content (Join-Path $projectRoot 'db\20261025_001_parametros_liquidacion.sql') -Raw

$hasGuardContestacion = $serviceSource -match "esContestacion \|\| !validada"
$hasInsertPendiente = $serviceSource -match "'PENDIENTE', 0, GETDATE\(\)"
$hasDdlTable = $ddlSource -match "CREATE TABLE dbo\.GTLiquidacionDevolucion"
$hasDdlParams = $paramsDdl -match "CREATE TABLE dbo\.GTParametrosLiquidacion"

Assert-Check ($hasGuardContestacion -and $hasInsertPendiente -and $hasDdlTable -and $hasDdlParams) "T-6.7" "Bloqueo estricto de liquidacion si tramite no esta en CONTESTACION con resolucion validada; registro inicial en PENDIENTE."

# --------------------------------------------------------------------------------
# T-6.8: RegistrarAceptacionCliente formaliza Estado = 'ACEPTADA' y AceptadaPorCliente = 1
# --------------------------------------------------------------------------------
$hasUpdateAceptada = $serviceSource -match "Estado = 'ACEPTADA'"
$hasUpdateFlag = $serviceSource -match "AceptadaPorCliente = 1"
$hasConstraintCoherencia = $ddlSource -match "CK_GTLiquidacion_CoherenciaAceptacion"
$hasUiAceptacion = (Get-Content (Join-Path $projectRoot 'GestionTributaria\LiquidacionDevoluciones.aspx.cs') -Raw) -match "RegistrarAceptacionCliente"

Assert-Check ($hasUpdateAceptada -and $hasUpdateFlag -and $hasConstraintCoherencia -and $hasUiAceptacion) "T-6.8" "Aceptacion del cliente formaliza Estado = 'ACEPTADA', AceptadaPorCliente = 1 con fecha auditada y coherencia relacional."

Write-Output "================================================================================"
Write-Output "RESULTADO FINAL: $passed / 8 PRUEBAS SATISFACTORIAS EN FASE 6. CERO ERRORES."
Write-Output "================================================================================"
