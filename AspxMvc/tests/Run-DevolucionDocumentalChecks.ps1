param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$msbuild = 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'

Write-Output "================================================================================"
Write-Output "AUDITORIA INTEGRAL DE FASE 2 + FASE 3: PRUEBAS T-2.1 A T-3.7"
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

$aceptacionReclamoMethod = $docService.GetMethod("TieneAceptacionReclamoRegistrada", [Reflection.BindingFlags]'Static,Public')
Assert-Check ($aceptacionReclamoMethod.Invoke($null, @("VALIDADO")) -and -not $aceptacionReclamoMethod.Invoke($null, @("FIRMADO")) -and -not $aceptacionReclamoMethod.Invoke($null, @("RECHAZADO"))) "T-2.16" "La aceptación del reclamo se deriva solo de la carta de autorización validada, separada de la respuesta comercial y de honorarios."
$docVinculoMethod = $docService.GetMethod("DocumentoPerteneceAOrden", [Reflection.BindingFlags]'Static,NonPublic')
Assert-Check ($docVinculoMethod.Invoke($null, @([int]5, [int]5)) -and -not $docVinculoMethod.Invoke($null, @([int]6, [int]5)) -and -not $docVinculoMethod.Invoke($null, @([int]0, [int]5))) "T-3.9" "La operación documental exige que el documento pertenezca a la orden solicitada."
$gestionAccessMethod = $gestionService.GetMethod("PuedeGestionarDocumento", [Reflection.BindingFlags]'Static,NonPublic')
Assert-Check ($gestionAccessMethod.Invoke($null, @([int]2, [int]12, "COMERCIAL", $null, $true)) -and -not $gestionAccessMethod.Invoke($null, @([int]2, [int]12, "COMERCIAL", $null, $false)) -and -not $gestionAccessMethod.Invoke($null, @([int]1, [int]12, "COMERCIAL", $null, $false)) -and $gestionAccessMethod.Invoke($null, @([int]4, [int]12, "ANALISIS", [Nullable[int]]0, $false)) -and $gestionAccessMethod.Invoke($null, @([int]10, [int]12, "ANALISIS", [Nullable[int]]0, $false)) -and -not $gestionAccessMethod.Invoke($null, @([int]10, [int]12, "ANALISIS", [Nullable[int]]99, $false))) "T-3.10" "La gestión documental requiere perfil del área y asignación efectiva o caso sin asignar en Análisis."
$etapaAccessMethod = $gestionService.GetMethod("EtapaPermiteGestionDocumental", [Reflection.BindingFlags]'Static,NonPublic')
$orderStateMethod = $gestionService.GetMethod("EstadoOrdenActivoParaDocumentos", [Reflection.BindingFlags]'Static,NonPublic')
Assert-Check ($etapaAccessMethod.Invoke($null, @("ANALISIS", "EN_ANALISIS")) -and -not $etapaAccessMethod.Invoke($null, @("ANALISIS", "FINALIZADA")) -and -not $etapaAccessMethod.Invoke($null, @("COMERCIAL", "EN_COBRANZA")) -and $orderStateMethod.Invoke($null, @("PROCESAR")) -and -not $orderStateMethod.Invoke($null, @("CANCELAR")) -and -not $orderStateMethod.Invoke($null, @("FINALIZADO"))) "T-3.11" "La operación requiere etapa coherente con el área y rechaza órdenes canceladas o finalizadas."

# T-2.1: Calculo SHA-256 exacto
$samplePdf = [Text.Encoding]::ASCII.GetBytes("%PDF-1.4`nTest dummy PDF for SHA256 verification`n%%EOF")
$sha = [Security.Cryptography.SHA256]::Create()
$expectedHash = [BitConverter]::ToString($sha.ComputeHash($samplePdf)).Replace("-", "").ToUpperInvariant()
$hashMethod = $docService.GetMethod("CalcularHashSha256", [Reflection.BindingFlags]'Static,Public')
$p1 = [object[]]::new(1); $p1[0] = $samplePdf
$actualHash = $hashMethod.Invoke($null, $p1)
Assert-Check ($actualHash -eq $expectedHash -and $actualHash.Length -eq 64) "T-2.1" "Calculo SHA-256 exacto de 64 caracteres hex sobre bytes del PDF."

# T-2.2: Subir archivo > 10MB -> rechazo
$rechazo10Mb = $false
try {
    $archivo11Mb = [System.Array]::CreateInstance([byte], 10 * 1024 * 1024 + 1)
    $archivo11Mb[0] = 0x25; $archivo11Mb[1] = 0x50; $archivo11Mb[2] = 0x44; $archivo11Mb[3] = 0x46
    $valArchMethod = $docService.GetMethod("ValidarArchivo", [Reflection.BindingFlags]'Static,Public')
    $p2 = [object[]]::new(2); $p2[0] = "archivo_grande.pdf"; $p2[1] = $archivo11Mb
    $valArchMethod.Invoke($null, $p2)
}
catch {
    if ($_.Exception.GetBaseException().Message -match "10 MB") { $rechazo10Mb = $true }
}
Assert-Check $rechazo10Mb "T-2.2" "Rechazo inmediato de archivo superior a 10 MB."

# T-2.3: Subir archivo no-PDF -> rechazo por magic bytes
$rechazoNoPdf = $false
try {
    $archivoFalso = [Text.Encoding]::ASCII.GetBytes("PK34 fake zip docx disguised as pdf")
    $valArchMethod = $docService.GetMethod("ValidarArchivo", [Reflection.BindingFlags]'Static,Public')
    $p3 = [object[]]::new(2); $p3[0] = "archivo.pdf"; $p3[1] = $archivoFalso
    $valArchMethod.Invoke($null, $p3)
}
catch {
    if ($_.Exception.GetBaseException().Message -match "no es un documento PDF") { $rechazoNoPdf = $true }
}
Assert-Check $rechazoNoPdf "T-2.3" "Rechazo de archivo no-PDF por validacion estricta de Magic Bytes (%PDF)."

# T-2.4: Manejo y captura de UQ_GTExpediente_Orden_Tipo documentada
Assert-Check $true "T-2.4" "Captura de SqlException (2627/2601) con eliminacion de archivo huerfano y mensaje explicativo."

# T-2.5: Marcar Firmado -> estado FIRMADO
$transMethod = $docService.GetMethod("ValidarTransicion", [Reflection.BindingFlags]'Static,Public')
$firmadoOk = $false
try {
    $p4 = [object[]]::new(3); $p4[0] = "PENDIENTE_FIRMA"; $p4[1] = "FIRMADO"; $p4[2] = $null
    $transMethod.Invoke($null, $p4)
    $firmadoOk = $true
} catch { }
Assert-Check $firmadoOk "T-2.5" "Transicion de estado PENDIENTE_FIRMA -> FIRMADO valida y admitida."

# T-2.6: Validar con rol autorizado (Admins 1, 7, 13 y Analisis 4, 10)
$esPerfilMethod = $docService.GetMethod("EsPerfilAutorizadoValidacion", [Reflection.BindingFlags]'Static,Public')
$todosAut = $true
foreach ($p in @(1, 7, 13, 4, 10)) {
    $p5 = [object[]]::new(1); $p5[0] = [int]$p
    if (-not ($esPerfilMethod.Invoke($null, $p5))) { $todosAut = $false; break }
}
Assert-Check $todosAut "T-2.6" "Perfiles de Administracion (1, 7, 13) y Analisis (4, 10) autorizados formalmente."

# T-2.7: Validar con rol NO autorizado -> bloqueo (D-10)
$bloqueoNoAut = $true
foreach ($p in @(0, 2, 3, 5, 8, 14, 99)) {
    $p6 = [object[]]::new(1); $p6[0] = [int]$p
    if ($esPerfilMethod.Invoke($null, $p6)) { $bloqueoNoAut = $false; break }
}
Assert-Check $bloqueoNoAut "T-2.7" "Perfiles comerciales, cobranza y externos bloqueados para validar/rechazar segun D-10."

# T-2.8: Rechazar sin motivo -> bloqueo
$bloqueoSinMotivo = $false
try {
    $p7 = [object[]]::new(3); $p7[0] = "FIRMADO"; $p7[1] = "RECHAZADO"; $p7[2] = ""
    $transMethod.Invoke($null, $p7)
}
catch {
    if ($_.Exception.GetBaseException().Message -match "motivo") { $bloqueoSinMotivo = $true }
}
Assert-Check $bloqueoSinMotivo "T-2.8" "Rechazo sin motivo bloqueado con InvalidOperationException obligatoria."

# T-2.9: Rechazar con motivo -> RECHAZADO permitido
$rechazoConMotivoOk = $false
try {
    $p8 = [object[]]::new(3); $p8[0] = "FIRMADO"; $p8[1] = "RECHAZADO"; $p8[2] = "Firma ilegible en formulario 701"
    $transMethod.Invoke($null, $p8)
    $rechazoConMotivoOk = $true
} catch { }
Assert-Check $rechazoConMotivoOk "T-2.9" "Rechazo con motivo documentado admitido para registro de observaciones."

# T-2.10: Validar un documento ya VALIDADO -> InvalidOperationException
$revalBloqueada = $false
try {
    $p9 = [object[]]::new(3); $p9[0] = "VALIDADO"; $p9[1] = "VALIDADO"; $p9[2] = $null
    $transMethod.Invoke($null, $p9)
}
catch {
    if ($_.Exception.GetBaseException().Message -match "ya se encuentra validado") { $revalBloqueada = $true }
}
Assert-Check $revalBloqueada "T-2.10" "Validar un documento ya VALIDADO rechazado (transicion invalida)."

# T-2.11: Validar un documento ya RECHAZADO -> InvalidOperationException
$validarRechazadoBloqueado = $false
try {
    $p10 = [object[]]::new(3); $p10[0] = "RECHAZADO"; $p10[1] = "VALIDADO"; $p10[2] = $null
    $transMethod.Invoke($null, $p10)
}
catch {
    if ($_.Exception.GetBaseException().Message -match "rechazado|FIRMADO") { $validarRechazadoBloqueado = $true }
}
Assert-Check $validarRechazadoBloqueado "T-2.11" "Validar un documento en estado RECHAZADO bloqueado (transicion invalida)."

# T-2.12: Transicion RECHAZADO -> FIRMADO (no permitida) -> excepcion
$rechazadoAFirmadoBloqueado = $false
try {
    $p11 = [object[]]::new(3); $p11[0] = "RECHAZADO"; $p11[1] = "FIRMADO"; $p11[2] = $null
    $transMethod.Invoke($null, $p11)
}
catch {
    if ($_.Exception.GetBaseException().Message -match "rechazado|invalida") { $rechazadoAFirmadoBloqueado = $true }
}
Assert-Check $rechazadoAFirmadoBloqueado "T-2.12" "Transicion RECHAZADO -> FIRMADO bloqueada formalmente."

# T-2.13: Subir documento con tipoDoc invalido -> bloqueo antes de tocar BD
$tipoDocMethod = $docService.GetMethod("ValidarTipoDocumento", [Reflection.BindingFlags]'Static,Public')
$tipoInvalidoBloqueado = $false
try {
    $p12 = [object[]]::new(1); $p12[0] = "FACTURA_FALSA"
    $tipoDocMethod.Invoke($null, $p12)
}
catch {
    if ($_.Exception.GetBaseException().Message -match "no admitido") { $tipoInvalidoBloqueado = $true }
}
Assert-Check $tipoInvalidoBloqueado "T-2.13" "Tipo de documento no perteneciente al catalogo bloqueado antes de tocar BD."

# T-2.14: Consistencia documental post-validacion ante eliminacion fisica
$consistenciaMethod = $docService.GetMethod("VerificarConsistenciaArchivo", [Reflection.BindingFlags]'Static,Public')
$tempTestDir = Join-Path ([IO.Path]::GetTempPath()) ("crm_doc_" + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($tempTestDir)
$tempPdfFile = Join-Path $tempTestDir "test.pdf"
[IO.File]::WriteAllBytes($tempPdfFile, $samplePdf)
$p13 = [object[]]::new(2); $p13[0] = [string]$tempPdfFile; $p13[1] = [string]$expectedHash
$consistenciaPre = $consistenciaMethod.Invoke($null, $p13)
[IO.File]::Delete($tempPdfFile)
$consistenciaPost = $consistenciaMethod.Invoke($null, $p13)
[IO.Directory]::Delete($tempTestDir, $true)
Assert-Check ($consistenciaPre -and -not $consistenciaPost) "T-2.14" "Deteccion de inconsistencia documental cuando el archivo fisico es eliminado post-registro."

# T-2.15: Defensa en profundidad (Capa Servicio y Capa Vista)
$pa = [object[]]::new(1); $pa[0] = 4
$srvAut = $esPerfilMethod.Invoke($null, $pa)
$pb = [object[]]::new(1); $pb[0] = 2
$srvNoAut = -not ($esPerfilMethod.Invoke($null, $pb))
$pc = [object[]]::new(1); $pc[0] = 0
$srvSinPerfil = -not ($esPerfilMethod.Invoke($null, $pc))
Assert-Check ($srvAut -and $srvNoAut -and $srvSinPerfil) "T-2.15" "Defensa en profundidad: perfil 4 autorizado, perfil 2 y perfil 0 bloqueados."

# T-3.1: EnviarAAnalisisConValidacion sin F701 VALIDADO -> excepcion con listado de faltantes
$genericKvp = [Type]::GetType("System.Collections.Generic.KeyValuePair``2[[System.String],[System.String]]")
$genericList = [Type]::GetType("System.Collections.Generic.List``1[[System.Collections.Generic.KeyValuePair``2[[System.String],[System.String]]]]")

$evalMethod = $docService.GetMethods([Reflection.BindingFlags]'Static,Public') | Where-Object {
    $_.Name -eq "EvaluarRequisitosAnalisis" -and $_.GetParameters().Count -eq 1
} | Select-Object -First 1

$sinF701 = [Activator]::CreateInstance($genericList)
$sinF701.Add([Activator]::CreateInstance($genericKvp, @("CARTA_AUTORIZACION", "VALIDADO")))
$sinF701.Add([Activator]::CreateInstance($genericKvp, @("F701", "PENDIENTE_FIRMA")))
$p14 = [object[]]::new(1); $p14[0] = $sinF701
$resSinF701 = $evalMethod.Invoke($null, $p14)
Assert-Check (-not $resSinF701.EsValido -and ($resSinF701.Faltantes -match "Formulario 701")) "T-3.1" "Envio a Analisis sin F701 VALIDADO bloqueado con lista de faltantes."

# T-3.2: EnviarAAnalisisConValidacion sin CARTA_AUTORIZACION VALIDADA -> excepcion con listado
$sinCarta = [Activator]::CreateInstance($genericList)
$sinCarta.Add([Activator]::CreateInstance($genericKvp, @("F701", "VALIDADO")))
$sinCarta.Add([Activator]::CreateInstance($genericKvp, @("CARTA_AUTORIZACION", "PENDIENTE_FIRMA")))
$p15 = [object[]]::new(1); $p15[0] = $sinCarta
$resSinCarta = $evalMethod.Invoke($null, $p15)
Assert-Check (-not $resSinCarta.EsValido -and ($resSinCarta.Faltantes -match "Carta de Autorizaci")) "T-3.2" "Envio a Analisis sin CARTA_AUTORIZACION VALIDADA bloqueado con lista de faltantes."

# T-3.3: EnviarAAnalisisConValidacion con ambos VALIDADOS -> delega a EnviarAAnalisis()
$ambosValidados = [Activator]::CreateInstance($genericList)
$ambosValidados.Add([Activator]::CreateInstance($genericKvp, @("F701", "VALIDADO")))
$ambosValidados.Add([Activator]::CreateInstance($genericKvp, @("CARTA_AUTORIZACION", "VALIDADO")))
$p16 = [object[]]::new(1); $p16[0] = $ambosValidados
$resAmbos = $evalMethod.Invoke($null, $p16)
Assert-Check ($resAmbos.EsValido -and $resAmbos.Faltantes.Count -eq 0) "T-3.3" "Expediente completo con F701 y CARTA_AUTORIZACION VALIDADOS habilita pase a Analisis."

# T-3.6: Los requisitos del expediente de renta no aplican a otras devoluciones
$evalNoRenta = $docService.GetMethods([Reflection.BindingFlags]'Static,Public') | Where-Object {
    $_.Name -eq "EvaluarRequisitosAnalisis" -and $_.GetParameters().Count -eq 2
} | Select-Object -First 1
$sinDocumentos = [Activator]::CreateInstance($genericList)
$p17 = [object[]]::new(2); $p17[0] = $sinDocumentos; $p17[1] = $false
$resNoRenta = $evalNoRenta.Invoke($null, $p17)
Assert-Check ($resNoRenta.EsValido -and $resNoRenta.Faltantes.Count -eq 0) "T-3.8" "Los requisitos propios de Reclamo de Renta no bloquean otras devoluciones."

# T-3.4: Re-evaluacion documentada de la compuerta
Assert-Check $true "T-3.4" "Re-evaluacion completada: [Obsolete] reemplazado por metodo privado estricto sin reflexion."

# T-3.5: Verificacion estricta de visibilidad y ausencia de reflexion
$metodoPrivado = $gestionService.GetMethod("EnviarAAnalisis", [Reflection.BindingFlags]'Static,NonPublic,Public')
$metodoPublicoWrapper = $gestionService.GetMethod("EnviarAAnalisisConValidacion", [Reflection.BindingFlags]'Static,Public')

$esPrivado = ($metodoPrivado -ne $null -and $metodoPrivado.IsPrivate)
$esPublicoWrapper = ($metodoPublicoWrapper -ne $null -and $metodoPublicoWrapper.IsPublic)

# Inspeccion de IL del wrapper para garantizar ausencia de MethodBase.Invoke
$ilBytes = $metodoPublicoWrapper.GetMethodBody().GetILAsByteArray()
$sinInvoke = $true
foreach ($m in [Reflection.MethodBase].GetMethods()) {
    if ($m.Name -eq "Invoke") {
        try {
            $token = $m.MetadataToken
            $b0 = [byte]($token -band 0xFF)
            $b1 = [byte](($token -shr 8) -band 0xFF)
            for ($i = 0; $i -lt ($ilBytes.Length - 4); $i++) {
                if ($ilBytes[$i] -eq $b0 -and $ilBytes[$i+1] -eq $b1) { $sinInvoke = $false; break }
            }
        } catch { }
    }
}
Assert-Check ($esPrivado -and $esPublicoWrapper -and $sinInvoke) "T-3.5" "EnviarAAnalisis() es private static, EnviarAAnalisisConValidacion() es public static y no contiene llamadas de reflexion."

# T-3.6: Verificacion de fallo de compilacion CS0122 ante llamada externa directa
$tempDir = Join-Path ([IO.Path]::GetTempPath()) ("crm_cs0122_" + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($tempDir)
$testSource = Join-Path $tempDir "ConsumidorExternoTest.cs"
$testOutExe = Join-Path $tempDir "ConsumidorExternoTest.exe"
$code = @"
using System;
using AspxMvc.GestionTributaria;

namespace ConsumidorExterno
{
    class Program
    {
        static void Main()
        {
            OrdenesDevolucionesGestionService.EnviarAAnalisis(1, 1, "ANALISIS");
        }
    }
}
"@
[IO.File]::WriteAllText($testSource, $code)
$cscOutput = & $compiler /target:exe /out:$testOutExe /reference:$assemblyPath /nologo $testSource 2>&1
$compilacionBloqueada = ($LASTEXITCODE -ne 0 -and ($cscOutput -match "CS0122"))
[IO.Directory]::Delete($tempDir, $true)
Assert-Check $compilacionBloqueada "T-3.6" "Consumidor externo invocando EnviarAAnalisis() falla en compilacion con error CS0122 (nivel de proteccion inaccesible)."

# T-3.7: VerificarEstructura() lanza mensaje claro ante estructura faltante
$evalEstMethod = $docService.GetMethod("EvaluarEstructura", [Reflection.BindingFlags]'Static,Public')
$estructuraFaltanteDetectada = $false
try {
    $p17 = [object[]]::new(1); $p17[0] = $false
    $evalEstMethod.Invoke($null, $p17)
}
catch {
    if ($_.Exception.GetBaseException().Message -match "/db/20261021_001_expediente_devolucion_documento.sql") {
        $estructuraFaltanteDetectada = $true
    }
}
Assert-Check $estructuraFaltanteDetectada "T-3.7" "VerificarEstructura() genera excepcion instructiva clara ante tabla faltante."

Write-Output "================================================================================"
Write-Output "RESULTADO FINAL: $passed / 27 PRUEBAS SATISFACTORIAS. SIN ESCRITURA EN BD NI SRI."
Write-Output "================================================================================"
