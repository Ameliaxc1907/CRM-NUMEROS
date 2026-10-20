param([switch]$AutorizarEscrituras, [switch]$SoloCompilar)
$ErrorActionPreference = 'Stop'
if ($AutorizarEscrituras -eq $SoloCompilar) {
    throw 'Elija -SoloCompilar o, solo después de autorización humana explícita, -AutorizarEscrituras.'
}
$efactSqlRoot = Split-Path $PSScriptRoot -Parent
$efactSqlTemp = Join-Path ([IO.Path]::GetTempPath()) ('crm_efact_sql_checks_' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($efactSqlTemp)
$efactSqlClean = $true
try {
    Copy-Item -LiteralPath (Join-Path $efactSqlRoot 'bin/Newtonsoft.Json.dll') -Destination $efactSqlTemp
    $efactSqlExe = Join-Path $efactSqlTemp 'EfactPersistenciaSqlChecks.exe'
    $efactSqlSources = @(
        (Join-Path $efactSqlRoot 'GestionTributaria/Cliente360ActividadService.cs'),
        (Join-Path $PSScriptRoot 'EfactPersistenciaSqlChecks.cs'),
        (Join-Path $efactSqlRoot 'Clases/EfactRegistroResultado.cs'),
        (Join-Path $efactSqlRoot 'Clases/EfactRegistroCoordinador.cs'),
        (Join-Path $efactSqlRoot 'Clases/EfactVinculoRepositorio.cs')
    )
    & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /r:System.Data.dll /r:System.Xml.dll /r:System.Configuration.dll /r:System.Web.dll ("/r:" + (Join-Path $efactSqlTemp 'Newtonsoft.Json.dll')) ("/out:" + $efactSqlExe) $efactSqlSources
    if ($LASTEXITCODE -ne 0) { throw 'No compiló el ejecutor SQL Efact; no se ejecutaron pruebas SQL.' }
    if ($SoloCompilar) {
        $efactSqlClean = $true
        Write-Output 'Ejecutor SQL Efact compilado, sin abrir conexiones ni realizar escrituras.'
    } else {
        $efactSqlClean = $false
        Write-Output 'Prueba autorizada: máximo 2 CLIENTES ficticios y 10 vínculos. Sin HTTP. Los contadores IDENTITY/rowversion pueden avanzar.'
        $efactSqlManifest = Join-Path $efactSqlTemp 'recuperacion.json'
        & $efactSqlExe '--escrituras-autorizadas' $efactSqlRoot $efactSqlManifest
        if ($LASTEXITCODE -ne 0) { throw "Falló la comprobación SQL Efact. Conserve para revisión: $efactSqlTemp" }
        $efactSqlClean = $true
    }
} finally {
    $efactSqlResolved = [IO.Path]::GetFullPath($efactSqlTemp)
    if ($efactSqlClean -and $efactSqlResolved.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()), [StringComparison]::OrdinalIgnoreCase) -and [IO.Path]::GetFileName($efactSqlResolved).StartsWith('crm_efact_sql_checks_')) {
        Remove-Item -LiteralPath $efactSqlResolved -Recurse -Force
    } elseif (Test-Path -LiteralPath $efactSqlTemp) {
        Write-Output "Artefactos conservados para diagnóstico/recuperación: $efactSqlTemp"
    }
}
