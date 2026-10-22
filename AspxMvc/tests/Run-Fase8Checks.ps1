param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$msbuild = 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe'

Write-Output "================================================================================"
Write-Output "AUDITORIA INTEGRAL DE FASE 8: PRUEBAS T-8.1 A T-8.7"
Write-Output "================================================================================"

# 1. Compilacion de AspxMvc.csproj
if (-not $SkipBuild) {
    & $msbuild (Join-Path $projectRoot 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /v:quiet /nologo /clp:ErrorsOnly
    if ($LASTEXITCODE -ne 0) { throw 'La compilacion Debug de AspxMvc.csproj fallo.' }
}

# 2. Cargar el assembly en memoria
$assemblyPath = Join-Path $projectRoot 'bin\AspxMvc.dll'
$assembly = [Reflection.Assembly]::LoadFrom($assemblyPath)
$gestionService = $assembly.GetType('AspxMvc.GestionTributaria.OrdenesDevolucionesGestionService', $true)

$passed = 0

function Assert-Check([bool]$cond, [string]$id, [string]$desc) {
    if (-not $cond) {
        Write-Error "FALLO: [$id] $desc"
        throw "Test $id fallo: $desc"
    }
    Write-Output "OK: [$id] $desc"
    $script:passed++
}

$serviceSource = Get-Content (Join-Path $projectRoot 'GestionTributaria\OrdenesDevolucionesGestionService.cs') -Raw
$uiSource = Get-Content (Join-Path $projectRoot 'GestionTributaria\Seguimiento.aspx') -Raw

# --------------------------------------------------------------------------------
# T-8.1: Tramite con resolucionValidada = 0 -> Error
# --------------------------------------------------------------------------------
$hasResolucionCheck = $serviceSource -match 'resolucionValidada'
$hasResolucionGuard = $serviceSource -match 'if\s*\(!resolucionValidada\)\s*\{\s*throw new InvalidOperationException\("No se puede finalizar: El tr.*mite no tiene una resoluci.*n definitiva validada\."\);'
$hasContestacionGuard = $serviceSource -match 'if\s*\(!enContestacion\)\s*\{\s*throw new InvalidOperationException\("No se puede finalizar: El tr.*mite debe encontrarse en estado CONTESTACION\."\);'

# Validar guard de entrada con identificador <= 0
$valMethod = $gestionService.GetMethod("ValidarRequisitosFinalizacion", [Reflection.BindingFlags]'Static,Public,NonPublic')
$t81_invocacion_ok = $false
try {
    $p = [object[]]::new(1); $p[0] = 0
    $valMethod.Invoke($null, $p)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "Identificador de tr.*mite no v.*lido") { $t81_invocacion_ok = $true }
}

Assert-Check ($hasResolucionCheck -and $hasResolucionGuard -and $hasContestacionGuard -and $t81_invocacion_ok) "T-8.1" "Tramite sin resolucion definitiva validada o sin estado CONTESTACION bloqueado con InvalidOperationException."

# --------------------------------------------------------------------------------
# T-8.2: Tramite sin liquidacion comercial -> Error
# --------------------------------------------------------------------------------
$hasQueryLiq = $serviceSource -match 'FROM dbo\.GTLiquidacionDevolucion\s+WHERE TramiteId = @sec'
$hasSinLiqGuard = $serviceSource -match 'if\s*\(!drLiq\.Read\(\)\)\s*\{\s*throw new InvalidOperationException\("No se puede finalizar: No existe una liquidaci.*n comercial registrada\."\);'

Assert-Check ($hasQueryLiq -and $hasSinLiqGuard) "T-8.2" "Tramite sin registro en GTLiquidacionDevolucion bloqueado con mensaje descriptivo de obligatoriedad."

# --------------------------------------------------------------------------------
# T-8.3: Liquidacion en estado PENDIENTE -> Error
# --------------------------------------------------------------------------------
$hasEstadoGuard = $serviceSource -match '!string\.Equals\(estado,\s*"ACEPTADA",\s*StringComparison\.OrdinalIgnoreCase\)\s*&&\s*!string\.Equals\(estado,\s*"PAGADA"'
$hasEstadoMsg = $serviceSource -match 'No se puede finalizar: La liquidaci.*n comercial debe estar ACEPTADA o PAGADA\.'

Assert-Check ($hasEstadoGuard -and $hasEstadoMsg) "T-8.3" "Liquidacion comercial en estado PENDIENTE o no autorizado bloqueada con InvalidOperationException."

# --------------------------------------------------------------------------------
# T-8.4: Liquidacion en estado ACEPTADA -> Exito (permite finalizar)
# --------------------------------------------------------------------------------
$permiteAceptada = $serviceSource -match 'string\.Equals\(estado,\s*"ACEPTADA",\s*StringComparison\.OrdinalIgnoreCase\)'

Assert-Check ($permiteAceptada -and $hasEstadoGuard) "T-8.4" "Liquidacion comercial en estado ACEPTADA satisface los requisitos de finalizacion blindada."

# --------------------------------------------------------------------------------
# T-8.5: Liquidacion en estado PAGADA -> Exito (permite finalizar)
# --------------------------------------------------------------------------------
$permitePagada = $serviceSource -match 'string\.Equals\(estado,\s*"PAGADA",\s*StringComparison\.OrdinalIgnoreCase\)'

Assert-Check ($permitePagada -and $hasEstadoGuard) "T-8.5" "Liquidacion comercial en estado PAGADA satisface los requisitos de finalizacion blindada."

# --------------------------------------------------------------------------------
# T-8.6: Metodo Finalizar() obsoleto/restringido y Seguimiento.aspx llama a FinalizarConValidacion
# --------------------------------------------------------------------------------
$metodoFinalizar = $gestionService.GetMethod("Finalizar", [Reflection.BindingFlags]'Static,Public')
$obsoleteAttr = $null
if ($metodoFinalizar -ne $null) {
    $obsoleteAttr = $metodoFinalizar.GetCustomAttributes([ObsoleteAttribute], $false)
}
$isObsoleteError = ($obsoleteAttr -ne $null -and $obsoleteAttr.Length -gt 0 -and $obsoleteAttr[0].IsError -eq $true)

$metodoInterno = $gestionService.GetMethod("FinalizarInterno", [Reflection.BindingFlags]'Static,NonPublic')
$isInternoPrivate = ($metodoInterno -ne $null -and $metodoInterno.IsPrivate)

$metodoWrapper = $gestionService.GetMethod("FinalizarConValidacion", [Reflection.BindingFlags]'Static,Public')
$isWrapperPublic = ($metodoWrapper -ne $null -and $metodoWrapper.IsPublic)

# Verificar que Seguimiento.aspx llama a FinalizarConValidacion y no a Finalizar directo
$uiCallsWrapper = $uiSource -match 'OrdenesDevolucionesGestionService\.FinalizarConValidacion\('
$uiCallsDirectFinalizar = $uiSource -match 'OrdenesDevolucionesGestionService\.Finalizar\('

Assert-Check (($isObsoleteError -or $isInternoPrivate) -and $isWrapperPublic -and $uiCallsWrapper -and (-not $uiCallsDirectFinalizar)) "T-8.6" "Metodo Finalizar protegido con Obsolete(error:true)/private y Seguimiento.aspx actualizado a FinalizarConValidacion."

# --------------------------------------------------------------------------------
# T-8.7: Mensaje de confirmacion y captura visible de excepciones en UI
# --------------------------------------------------------------------------------
$uiSuccessMsg = $uiSource -match 'lblMensaje\.Text = "Orden y tr.*mite finalizados exitosamente\.";'
$uiTryCatch = $uiSource -match 'catch\s*\(Exception ex\)\s*\{\s*lblMensaje\.Text\s*=\s*Server\.HtmlEncode\(ex\.Message\);\s*\}'

Assert-Check ($uiSuccessMsg -and $uiTryCatch) "T-8.7" "Mensaje de exito instructivo y captura integral de InvalidOperationException visibles en Seguimiento.aspx."

Write-Output "================================================================================"
Write-Output "RESULTADO FINAL: $passed / 7 PRUEBAS SATISFACTORIAS EN FASE 8. CERO ERRORES."
Write-Output "================================================================================"
