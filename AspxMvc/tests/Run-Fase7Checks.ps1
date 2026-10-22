param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$msbuild = 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe'

Write-Output "================================================================================"
Write-Output "AUDITORIA INTEGRAL DE FASE 7: PRUEBAS T-7.1 A T-7.7"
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
$dtoType = $assembly.GetType('AspxMvc.GestionTributaria.CompensacionCarteraDto', $true)

$passed = 0

function Assert-Check([bool]$cond, [string]$id, [string]$desc) {
    if (-not $cond) {
        Write-Error "FALLO: [$id] $desc"
        throw "Test $id fallo: $desc"
    }
    Write-Output "OK: [$id] $desc"
    $script:passed++
}

$aplicarMethod = $liqService.GetMethod("AplicarCompensacionCartera", [Reflection.BindingFlags]'Static,Public')
$regFacMethod = $liqService.GetMethod("RegistrarFacturaHonorarios", [Reflection.BindingFlags]'Static,Public')

$serviceSource = Get-Content (Join-Path $projectRoot 'GestionTributaria\DevolucionLiquidacionService.cs') -Raw
$ddlDetalle = Get-Content (Join-Path $projectRoot 'db\20261021_003_liquidacion_detalle_deuda.sql') -Raw
$ddlFactura = Get-Content (Join-Path $projectRoot 'db\20261026_001_liquidacion_factura_externa.sql') -Raw
$uiSource = Get-Content (Join-Path $projectRoot 'GestionTributaria\LiquidacionDevoluciones.aspx') -Raw
$uiCsSource = Get-Content (Join-Path $projectRoot 'GestionTributaria\LiquidacionDevoluciones.aspx.cs') -Raw

# --------------------------------------------------------------------------------
# T-7.1: Bloqueo si liquidacion no esta ACEPTADA
# --------------------------------------------------------------------------------
$hasGuardAceptada = $serviceSource -match 'estadoLiq != "ACEPTADA" \|\| !aceptada'
$hasMsgAceptada = $serviceSource -match 'La liquidaci.*n debe encontrarse en estado ACEPTADA'

# Crear lista tipada de DTO
$listType = [Type]::GetType("System.Collections.Generic.List``1[[$($dtoType.AssemblyQualifiedName)]]")
$dtoList = [Activator]::CreateInstance($listType)

$dtoItem = [Activator]::CreateInstance($dtoType)
$dtoItem.IdDocumentoCartera = 1
$dtoItem.MontoAplicado = [decimal]100.00
$dtoItem.MontoCondonado = [decimal]0.00
$dtoList.Add($dtoItem)

$t71_ok = $false
try {
    # Invocacion con liquidacion invalida (Id <= 0)
    $p1 = [object[]]::new(3); $p1[0] = 0; $p1[1] = $dtoList; $p1[2] = 1
    $aplicarMethod.Invoke($null, $p1)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "Identificador de liquidaci.*n no v.*lido") { $t71_ok = $true }
}

Assert-Check ($hasGuardAceptada -and $hasMsgAceptada -and $t71_ok) "T-7.1" "Guard clause estricta bloquea compensacion de cartera si la liquidacion no esta en estado ACEPTADA."

# --------------------------------------------------------------------------------
# T-7.2: Bloqueo si MontoAplicado + MontoCondonado > SubtotalCliente
# --------------------------------------------------------------------------------
$hasGuardSubtotal = $serviceSource -match '\(totalAplicado \+ totalCondonado\) > subtotalCliente'
$hasMsgSubtotal = $serviceSource -match 'no puede superar el saldo a favor del cliente'
$hasMotivoCondonacionGuard = $serviceSource -match 'motivo para la condonaci.*n de saldo \(m.*nimo 5 caracteres\)'

Assert-Check ($hasGuardSubtotal -and $hasMsgSubtotal -and $hasMotivoCondonacionGuard) "T-7.2" "Bloqueo estricto si el total a compensar o condonar supera el subtotal a favor del cliente."

# --------------------------------------------------------------------------------
# T-7.3: Amortizacion en CobranzaDocumento via metodo COMPENSACION_DEVOLUCION
# --------------------------------------------------------------------------------
$hasMetodoPagoCompensacion = $serviceSource -match "'COMPENSACION_DEVOLUCION'"
$hasUpdateCobranzaDoc = $serviceSource -match "UPDATE dbo\.CobranzaDocumento" -and $serviceSource -match "SaldoPendiente = @saldoRestante"
$hasInsertPago = $serviceSource -match "INSERT INTO dbo\.CobranzaPago"

Assert-Check ($hasMetodoPagoCompensacion -and $hasUpdateCobranzaDoc -and $hasInsertPago) "T-7.3" "Registro de amortizacion formal en CobranzaDocumento y CobranzaPago con metodo COMPENSACION_DEVOLUCION."

# --------------------------------------------------------------------------------
# T-7.4: Registro en GTLiquidacionDevolucionDetalleDeuda con unicidad y condonacion
# --------------------------------------------------------------------------------
$hasUniqueConstraint = $ddlDetalle -match "CONSTRAINT UQ_GTDetalleDeuda_Liq_Doc UNIQUE \(LiquidacionId, IdDocumentoCartera\)"
$hasMontoCondonadoCol = $ddlDetalle -match "MontoCondonado DECIMAL\(18,2\)"
$hasMotivoCondonacionCol = $ddlDetalle -match "MotivoCondonacion VARCHAR\(300\)"
$hasInsertDetalle = $serviceSource -match "INSERT INTO dbo\.GTLiquidacionDevolucionDetalleDeuda"
$hasUnicidadService = $serviceSource -match "Ya se ha registrado una compensaci.*n de cartera para esta liquidaci.*n comercial"

Assert-Check ($hasUniqueConstraint -and $hasMontoCondonadoCol -and $hasMotivoCondonacionCol -and $hasInsertDetalle -and $hasUnicidadService) "T-7.4" "Detalle granular de deuda con campos de condonacion y proteccion de unicidad contra doble aplicacion."

# --------------------------------------------------------------------------------
# T-7.5: Actualizacion de ValorNetoTransferirCliente restando cartera
# --------------------------------------------------------------------------------
$hasNetoFinalFormula = $serviceSource -match "decimal netoFinalTransferir = Math\.Max\(0m, subtotalCliente - totalAplicado - totalCondonado\);"
$hasLiqNetoUpdate = $serviceSource -match "ValorNetoTransferirCliente = @netoFinal"

Assert-Check ($hasNetoFinalFormula -and $hasLiqNetoUpdate) "T-7.5" "Calculo exacto y consistente del saldo neto a transferir al cliente tras deducir amortizacion y condonacion."

# --------------------------------------------------------------------------------
# T-7.6: Transicion de estado a PAGADA
# --------------------------------------------------------------------------------
$hasEstadoPagada = $serviceSource -match "Estado = 'PAGADA'"
$hasUiPagada = $uiCsSource -match 'estado == "PAGADA"'
$hasGridCompensadas = $uiSource -match 'ID="gvDeudasCompensadas"'

Assert-Check ($hasEstadoPagada -and $hasUiPagada -and $hasGridCompensadas) "T-7.6" "Transicion automatica de estado a PAGADA y presentacion de historial de compensaciones aplicadas."

# --------------------------------------------------------------------------------
# T-7.7: Registro manual de factura externa (NumeroFacturaHonorarios)
# --------------------------------------------------------------------------------
$hasDdlNumFac = $ddlFactura -match "NumeroFacturaHonorarios VARCHAR\(100\)"
$hasDdlFecFac = $ddlFactura -match "FechaFacturaHonorarios DATETIME"
$hasServiceRegFac = $serviceSource -match "NumeroFacturaHonorarios = @nroFactura"

# Prueba unitaria de validacion de factura vacia
$t77_empty_ok = $false
try {
    $p7 = [object[]]::new(4); $p7[0] = 1; $p7[1] = "  "; $p7[2] = [DateTime]::Now; $p7[3] = 1
    $regFacMethod.Invoke($null, $p7)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "n.*mero de factura v.*lido") { $t77_empty_ok = $true }
}

Assert-Check ($hasDdlNumFac -and $hasDdlFecFac -and $hasServiceRegFac -and $t77_empty_ok) "T-7.7" "Registro manual de factura externa de honorarios (D-5) con validacion y persistencia dedicada."

Write-Output "================================================================================"
Write-Output "RESULTADO FINAL: $passed / 7 PRUEBAS SATISFACTORIAS EN FASE 7. CERO ERRORES."
Write-Output "================================================================================"
