param([switch]$AutorizarEscrituras, [switch]$SoloCompilar, [string]$RecuperarManifiesto)
$ErrorActionPreference = 'Stop'
if ($AutorizarEscrituras -eq $SoloCompilar) {
    throw 'Elija -SoloCompilar o, después de autorización humana explícita, -AutorizarEscrituras.'
}
if ($RecuperarManifiesto -and -not $AutorizarEscrituras) { throw 'La limpieza de recuperación requiere autorización explícita mediante -AutorizarEscrituras.' }
$efactOpsRoot = Split-Path $PSScriptRoot -Parent
$efactOpsTemp = Join-Path ([IO.Path]::GetTempPath()) ('crm_efact_ops_sql_' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($efactOpsTemp)
$efactOpsClean = $true
try {
    Copy-Item -LiteralPath (Join-Path $efactOpsRoot 'bin/Newtonsoft.Json.dll') -Destination $efactOpsTemp
    $efactOpsExe = Join-Path $efactOpsTemp 'EfactOperacionesSqlChecks.exe'
    $efactOpsSources = @(
        (Join-Path $efactOpsRoot 'GestionTributaria/Cliente360ActividadService.cs'),
        (Join-Path $PSScriptRoot 'EfactOperacionesSqlChecks.cs'),
        (Join-Path $efactOpsRoot 'Clases/EfactOperacionRepositorio.cs'),
        (Join-Path $efactOpsRoot 'Clases/EfactApiTransporte.cs'),
        (Join-Path $efactOpsRoot 'Clases/EfactRegistroResultado.cs'),
        (Join-Path $efactOpsRoot 'Clases/EfactVinculoRepositorio.cs')
    )
    & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /r:System.Data.dll /r:System.Xml.dll /r:System.Net.Http.dll /r:System.Configuration.dll /r:System.Web.dll ("/r:" + (Join-Path $efactOpsTemp 'Newtonsoft.Json.dll')) ("/out:" + $efactOpsExe) $efactOpsSources
    if ($LASTEXITCODE -ne 0) { throw 'No compiló el ejecutor; ninguna prueba SQL ejecutada.' }
    if ($SoloCompilar) {
        Write-Output 'Ejecutor de operaciones compilado offline: sin conexiones SQL ni HTTP.'
    } else {
        $efactOpsClean = $false
        if ($RecuperarManifiesto) {
            $efactRecoveryPath = [IO.Path]::GetFullPath($RecuperarManifiesto)
            Write-Output 'Recuperación autorizada: únicamente verificar y limpiar los IDs/GUID del manifiesto; sin crear fixtures ni ejecutar los casos.'
            & $efactOpsExe '--limpieza-autorizada' $efactOpsRoot $efactRecoveryPath
        } else {
            Write-Output 'Máximo autorizado: 2 clientes, 2 vínculos, 2 ventas ficticias, 1 factura local ficticia y 10 operaciones (17 filas). Sin HTTP. Los contadores IDENTITY/rowversion pueden avanzar.'
            & $efactOpsExe '--escrituras-autorizadas' $efactOpsRoot (Join-Path $efactOpsTemp 'recuperacion.json')
        }
        if ($LASTEXITCODE -ne 0) { throw "Prueba no aprobada. Conserve el manifiesto y el ejecutor: $efactOpsTemp" }
        $efactOpsClean = $true
    }
} finally {
    $efactOpsResolved = [IO.Path]::GetFullPath($efactOpsTemp)
    if ($efactOpsClean -and $efactOpsResolved.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()), [StringComparison]::OrdinalIgnoreCase) -and [IO.Path]::GetFileName($efactOpsResolved).StartsWith('crm_efact_ops_sql_')) {
        Remove-Item -LiteralPath $efactOpsResolved -Recurse -Force
    } elseif (Test-Path -LiteralPath $efactOpsTemp) {
        Write-Output "Artefactos para diagnóstico/recuperación: $efactOpsTemp"
    }
}
