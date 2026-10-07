param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (!$SkipBuild) {
    $msbuild = 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe'
    & $msbuild (Join-Path $projectRoot 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /v:quiet /nologo /clp:ErrorsOnly
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del CRM' }
}

$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('crm_password_checks_' + [Guid]::NewGuid().ToString('N'))
$testFiles = @()
$testDirs = @($testRoot)
try {
    New-Item -ItemType Directory -Path $testRoot | Out-Null
    foreach ($file in @('AspxMvc.dll', 'EntityFramework.dll')) {
        $destination = Join-Path $testRoot $file
        $testFiles += $destination
        Copy-Item -LiteralPath (Join-Path $projectRoot "bin\$file") -Destination $destination
    }
    $executable = Join-Path $testRoot 'CambioPasswordChecks.exe'
    $testFiles += $executable
    & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo "/out:$executable" (Join-Path $PSScriptRoot 'CambioPasswordChecks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de comprobaciones' }
    & $executable (Join-Path $testRoot 'AspxMvc.dll')
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las comprobaciones de contraseña' }
    $testConfiguration = $executable + '.config'
    $testFiles += $testConfiguration
    foreach ($activationValue in @('false', 'invalid', 'true')) {
        '<configuration><appSettings><add key="CambioPasswordObligatorioActivo" value="' + $activationValue + '" /></appSettings></configuration>' | Set-Content -LiteralPath $testConfiguration
        $expectedActivation = if ($activationValue -eq 'true') { 'true' } else { 'false' }
        & $executable (Join-Path $testRoot 'AspxMvc.dll') $expectedActivation
        if ($LASTEXITCODE -ne 0) { throw "Falló la configuración de activación: $activationValue" }
    }

    $externalConfiguration = Join-Path $testRoot 'CambioPasswordObligatorio.config'
    $testFiles += $externalConfiguration
    foreach ($activationValue in @('true', 'false')) {
        $oppositeValue = if ($activationValue -eq 'true') { 'false' } else { 'true' }
        '<configuration><appSettings file="CambioPasswordObligatorio.config"><add key="CambioPasswordObligatorioActivo" value="' + $oppositeValue + '" /></appSettings></configuration>' | Set-Content -LiteralPath $testConfiguration
        '<appSettings><add key="CambioPasswordObligatorioActivo" value="' + $activationValue + '" /></appSettings>' | Set-Content -LiteralPath $externalConfiguration
        & $executable (Join-Path $testRoot 'AspxMvc.dll') $activationValue
        if ($LASTEXITCODE -ne 0) { throw "Falló el interruptor externo: $activationValue" }
    }

    # Compila únicamente la nueva página, sin Global.asax ni configuración/conexión del CRM.
    $siteRoot = Join-Path $testRoot 'site'
    $siteBin = Join-Path $siteRoot 'bin'
    $sitePages = Join-Path $siteRoot 'PaginasUsuarios'
    $siteContent = Join-Path $siteRoot 'Content'
    foreach ($directory in @($siteRoot, $siteBin, $sitePages, $siteContent)) {
        $testDirs += $directory
        New-Item -ItemType Directory -Path $directory | Out-Null
    }
    foreach ($library in (Get-ChildItem -LiteralPath (Join-Path $projectRoot 'bin') -Filter '*.dll')) {
        $destination = Join-Path $siteBin $library.Name
        $testFiles += $destination
        Copy-Item -LiteralPath $library.FullName -Destination $destination
    }
    foreach ($relativePath in @('PaginasUsuarios\CambiarPassword.aspx', 'Content\cambio-password.css')) {
        $destination = Join-Path $siteRoot $relativePath
        $testFiles += $destination
        Copy-Item -LiteralPath (Join-Path $projectRoot $relativePath) -Destination $destination
    }
    $configuration = Join-Path $siteRoot 'Web.config'
    $testFiles += $configuration
    '<configuration><system.web><compilation targetFramework="4.7.2" /></system.web></configuration>' | Set-Content -LiteralPath $configuration
    & 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\aspnet_compiler.exe' -nologo -v / -p $siteRoot
    if ($LASTEXITCODE -ne 0) { throw 'Falló la precompilación de CambiarPassword.aspx' }
    Write-Output 'OK: nueva página ASP.NET precompilada de forma aislada, sin ejecutar la aplicación ni SQL.'
}
finally {
    foreach ($file in $testFiles) {
        if (Test-Path -LiteralPath $file) { Remove-Item -LiteralPath $file }
    }
    for ($index = $testDirs.Count - 1; $index -ge 0; $index--) {
        if (Test-Path -LiteralPath $testDirs[$index]) { Remove-Item -LiteralPath $testDirs[$index] }
    }
}
