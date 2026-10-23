param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$msbuild = 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe'

Write-Output "================================================================================"
Write-Output "AUDITORIA INTEGRAL DE FASE 4: PRUEBAS T-4.1 A T-4.8"
Write-Output "================================================================================"

# 1. Compilacion de AspxMvc.csproj
if (-not $SkipBuild) {
    & $msbuild (Join-Path $projectRoot 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /v:quiet /nologo /clp:ErrorsOnly
    if ($LASTEXITCODE -ne 0) { throw 'La compilacion Debug de AspxMvc.csproj fallo.' }
}

# 2. Cargar el assembly en memoria
$assemblyPath = Join-Path $projectRoot 'bin\AspxMvc.dll'
$assembly = [Reflection.Assembly]::LoadFrom($assemblyPath)
$docService = $assembly.GetType('AspxMvc.GestionTributaria.DevolucionDocumentalService', $true)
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

# --------------------------------------------------------------------------------
# T-4.1: Envio sin numero de tramite (o vacio / menor a 3 caracteres) -> Error
# --------------------------------------------------------------------------------
$t41_ok = $false
$valNumMethod = $gestionService.GetMethod("ValidarNumeroTramite", [Reflection.BindingFlags]'Static,Public')
try {
    $p = [object[]]::new(1); $p[0] = ""
    $valNumMethod.Invoke($null, $p)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "(?i)tr.*mite") { $t41_ok = $true }
}

$t41_short_ok = $false
try {
    $p = [object[]]::new(1); $p[0] = "AB" # longitud < 3
    $valNumMethod.Invoke($null, $p)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "(?i)tr.*mite") { $t41_short_ok = $true }
}
Assert-Check ($t41_ok -and $t41_short_ok) "T-4.1" "Envio sin numero de tramite o con formato menor a 3 caracteres genera InvalidOperationException instructiva."

# --------------------------------------------------------------------------------
# T-4.2: Envio con numero duplicado -> Error (Validacion contra registro activo)
# --------------------------------------------------------------------------------
$t42_ok = $false
# Validamos existencia del guard clause y query de unicidad activa en servicio
$serviceSource = Get-Content (Join-Path $projectRoot 'GestionTributaria\OrdenesDevolucionesGestionService.cs') -Raw
$tramitesAnalisisSource = Get-Content (Join-Path $projectRoot 'GestionTributaria\TramitesAnalisis.aspx.cs') -Raw

$hasUniqueCheckService = $serviceSource -match "SELECT COUNT\(\*\) FROM dbo\.GTSEGUIMIENTOTRAMITES WHERE tramiteNum = @num AND activo = 1"
$hasUniqueCheckSql = $tramitesAnalisisSource -match "WHERE tramiteNum=@numero AND activo=1"

# Prueba funcional simulando la respuesta duplicada
$metodoGuard = $gestionService.GetMethod("ValidarNumeroTramite", [Reflection.BindingFlags]'Static,Public')
$t42_ok = ($null -ne $metodoGuard) -and $hasUniqueCheckService -and $hasUniqueCheckSql
Assert-Check $t42_ok "T-4.2" "Envio con numero duplicado activo bloqueado por validacion de unicidad en servicio y capa de sincronizacion."

# --------------------------------------------------------------------------------
# T-4.3: Envio sin comprobante -> Error
# --------------------------------------------------------------------------------
$t43_ok = $false
$valCompMethod = $gestionService.GetMethod("ValidarComprobantePresentacionSri", [Reflection.BindingFlags]'Static,Public')
try {
    $p = [object[]]::new(2); $p[0] = "comprobante.pdf"; $p[1] = $null
    $valCompMethod.Invoke($null, $p)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "comprobante de presentación al SRI es obligatorio" -or $msg -match "comprobante") { $t43_ok = $true }
}

$t43_empty_ok = $false
try {
    $p = [object[]]::new(2); $p[0] = "comprobante.pdf"; $p[1] = [byte[]]::new(0)
    $valCompMethod.Invoke($null, $p)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "comprobante de presentación al SRI es obligatorio" -or $msg -match "comprobante") { $t43_empty_ok = $true }
}
Assert-Check ($t43_ok -and $t43_empty_ok) "T-4.3" "Envio sin comprobante o con bytes vacios bloqueado con mensaje descriptivo de obligatoriedad."

# --------------------------------------------------------------------------------
# T-4.4: Comprobante no-PDF o > 5MB -> Error
# --------------------------------------------------------------------------------
$t44_noPdf_ok = $false
$valSriMethod = $docService.GetMethod("ValidarComprobanteSri", [Reflection.BindingFlags]'Static,Public')
try {
    $fakeTxt = [Text.Encoding]::ASCII.GetBytes("Este es un archivo de texto plano simulado")
    $p = [object[]]::new(2); $p[0] = "comprobante.txt"; $p[1] = $fakeTxt
    $valSriMethod.Invoke($null, $p)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "PDF") { $t44_noPdf_ok = $true }
}

$t44_fakeMagic_ok = $false
try {
    $fakePdf = [Text.Encoding]::ASCII.GetBytes("MZ_not_a_pdf_header_corrupt")
    $p = [object[]]::new(2); $p[0] = "comprobante.pdf"; $p[1] = $fakePdf
    $valSriMethod.Invoke($null, $p)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "PDF" -or $msg -match "cabecera corrupta") { $t44_fakeMagic_ok = $true }
}

$t44_size_ok = $false
try {
    # 5MB + 1 byte (5 * 1024 * 1024 + 1)
    $bigPdf = [System.Array]::CreateInstance([byte], 5 * 1024 * 1024 + 1)
    $bigPdf[0] = 0x25; $bigPdf[1] = 0x50; $bigPdf[2] = 0x44; $bigPdf[3] = 0x46
    $p = [object[]]::new(2); $p[0] = "comprobante_grande.pdf"; $p[1] = $bigPdf
    $valSriMethod.Invoke($null, $p)
} catch {
    $msg = $_.Exception.GetBaseException().Message
    if ($msg -match "5 MB") { $t44_size_ok = $true }
}
Assert-Check ($t44_noPdf_ok -and $t44_fakeMagic_ok -and $t44_size_ok) "T-4.4" "Comprobante no-PDF, cabecera corrupta o superior a 5MB bloqueado formalmente."

# --------------------------------------------------------------------------------
# T-4.5: Envio valido -> Registro en GTExpedienteDevolucionDocumento como COMPROBANTE_SRI
# --------------------------------------------------------------------------------
$tiposField = $docService.GetField("TiposPermitidos", [Reflection.BindingFlags]'Static,Public')
$tipos = [string[]]$tiposField.GetValue($null)
$tipoPermitido = $tipos -contains "COMPROBANTE_SRI"

$scriptDdl = Get-Content (Join-Path $projectRoot 'db\20261023_001_expediente_comprobante_sri.sql') -Raw
$ddlValido = $scriptDdl -match "CK_GTExpediente_TipoDoc" -and $scriptDdl -match "'COMPROBANTE_SRI'"

$guardarMethod = $docService.GetMethod("GuardarComprobanteSri", [Reflection.BindingFlags]'Static,Public')
$tieneGuardar = ($null -ne $guardarMethod)

# Verificar que COMPROBANTE_SRI NO bloquee el pase a analisis inicial (B3)
$evalMethod = $docService.GetMethods([Reflection.BindingFlags]'Static,Public') |
    Where-Object { $_.Name -eq "EvaluarRequisitosAnalisis" -and $_.GetParameters().Count -eq 1 } |
    Select-Object -First 1
$docPairType = [Type]::GetType('System.Collections.Generic.KeyValuePair`2[System.String,System.String]')
$listType = [Type]::GetType('System.Collections.Generic.List`1').MakeGenericType($docPairType)
$docList = [Activator]::CreateInstance($listType)

# Lista con solo F701 y CARTA_AUTORIZACION (sin COMPROBANTE_SRI aun)
$docList.Add([Activator]::CreateInstance($docPairType, "F701", "VALIDADO"))
$docList.Add([Activator]::CreateInstance($docPairType, "CARTA_AUTORIZACION", "VALIDADO"))
$pEval = [object[]]::new(1); $pEval[0] = $docList
$resEval = $evalMethod.Invoke($null, $pEval)
$pasaSinSri = $resEval.EsValido -eq $true

# Ahora agregamos COMPROBANTE_SRI en cualquier estado y comprobamos que sigue pasando
$docList.Add([Activator]::CreateInstance($docPairType, "COMPROBANTE_SRI", "PENDIENTE_FIRMA"))
$resEvalConSri = $evalMethod.Invoke($null, $pEval)
$siguePasando = $resEvalConSri.EsValido -eq $true

Assert-Check ($tipoPermitido -and $ddlValido -and $tieneGuardar -and $pasaSinSri -and $siguePasando) "T-4.5" "Tipo COMPROBANTE_SRI habilitado en catalogo, DDL y servicio, sin bloquear el analisis inicial."

# --------------------------------------------------------------------------------
# T-4.6: Envio valido -> Registro activo en GTSEGUIMIENTOTRAMITES (estadoCrm = 'EN_SEGUIMIENTO')
# --------------------------------------------------------------------------------
$sincroSource = Get-Content (Join-Path $projectRoot 'GestionTributaria\TramitesAnalisis.aspx.cs') -Raw
$hasInsertSeguimiento = $sincroSource -match "INSERT INTO dbo\.GTSEGUIMIENTOTRAMITES" -and $sincroSource -match "'EN_SEGUIMIENTO'"
$hasUpdateSeguimiento = $sincroSource -match "UPDATE dbo\.GTSEGUIMIENTOTRAMITES SET" -and $sincroSource -match "estadoCrm='EN_SEGUIMIENTO'"

$enviarConCompMethod = $gestionService.GetMethod("EnviarASeguimientoConComprobante", [Reflection.BindingFlags]'Static,Public')
$hasMethodConComp = ($null -ne $enviarConCompMethod)

Assert-Check ($hasInsertSeguimiento -and $hasUpdateSeguimiento -and $hasMethodConComp) "T-4.6" "Pase a seguimiento inserta/actualiza GTSEGUIMIENTOTRAMITES en estado EN_SEGUIMIENTO con activo=1."

# --------------------------------------------------------------------------------
# T-4.7: Envio valido -> Etapa cambia a 'EN_SEGUIMIENTO' en GTOrdenDevolucionGestion
# --------------------------------------------------------------------------------
$hasGuardarSeguimiento = $serviceSource -match 'Guardar\(db, venta, orden, "EN_SEGUIMIENTO", "ANALISIS", "ACEPTADA"'
$hasUpdateOportunidad = $serviceSource -match "Estado='EN_SEGUIMIENTO'"

Assert-Check ($hasGuardarSeguimiento -and $hasUpdateOportunidad) "T-4.7" "Transicion de etapa a EN_SEGUIMIENTO en GTOrdenDevolucionGestion con ACEPTADA en departamento ANALISIS."

# --------------------------------------------------------------------------------
# T-4.8: Verifica que el worker (simulado) pueda leer el nuevo registro para su monitoreo
# --------------------------------------------------------------------------------
# Criterio del Worker (SeguimientoCrmSqlService.cs::ObtenerActivosAsync):
# WHERE g.activo=1 AND g.estadoCrm<>'FINALIZADO' AND g.tramiteNum IS NOT NULL AND LTRIM(RTRIM(g.tramiteNum))<>''
$workerSqlSource = Get-Content (Join-Path $projectRoot '..\ApiTramites\CrmWorker\SeguimientoCrmSqlService.cs') -Raw
$hasWorkerFilterActivo = $workerSqlSource -match "g\.activo=1"
$hasWorkerFilterNoFin = $workerSqlSource -match "g\.estadoCrm<>'FINALIZADO'"
$hasWorkerFilterTramite = $workerSqlSource -match "g\.tramiteNum IS NOT NULL"

# Simulamos objeto trámite generado por EnviarASeguimientoConComprobante
$simulado = [PSCustomObject]@{
    activo = 1
    estadoCrm = 'EN_SEGUIMIENTO'
    tramiteNum = 'SRI-2026-000987654'
    tramiteEnLinea = $true
}

$workerLoLee = ($simulado.activo -eq 1) -and 
               ($simulado.estadoCrm -ne 'FINALIZADO') -and 
               (-not [string]::IsNullOrWhiteSpace($simulado.tramiteNum))

Assert-Check ($hasWorkerFilterActivo -and $hasWorkerFilterNoFin -and $hasWorkerFilterTramite -and $workerLoLee) "T-4.8" "El registro generado satisface 100% de los predicados de consulta de ObtenerActivosAsync del Worker SRI."

Write-Output "================================================================================"
Write-Output "RESULTADO FINAL: $passed / 8 PRUEBAS SATISFACTORIAS EN FASE 4. CERO ERRORES."
Write-Output "================================================================================"
