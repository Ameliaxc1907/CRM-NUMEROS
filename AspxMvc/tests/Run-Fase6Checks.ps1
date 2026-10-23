param([switch]$SkipBuild, [switch]$CompileOnly)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$msbuild = 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not $SkipBuild) {
    & $msbuild (Join-Path $projectRoot 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /v:quiet /nologo /clp:ErrorsOnly
    if ($LASTEXITCODE -ne 0) { throw 'La compilacion Debug fallo.' }
}
$testRoot = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$testDirectory = [IO.Path]::GetFullPath((Join-Path $testRoot ('crm_fase6_' + [Guid]::NewGuid().ToString('N'))))
if (-not $testDirectory.StartsWith($testRoot, [StringComparison]::OrdinalIgnoreCase)) { throw 'Directorio temporal no valido.' }
[void][IO.Directory]::CreateDirectory($testDirectory)
try {
    $testExecutable = Join-Path $testDirectory 'Fase6Checks.exe'
    $assemblyPath = Join-Path $projectRoot 'bin\AspxMvc.dll'
    & $compiler /nologo /target:exe /main:Fase6Checks "/out:$testExecutable" "/reference:$assemblyPath" (Join-Path $PSScriptRoot 'Fase5Checks.cs') (Join-Path $PSScriptRoot 'Fase6Checks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'No fue posible compilar las pruebas.' }
    if ($CompileOnly) { Write-Output 'FASE6_CHECKS_COMPILE_OK; pruebas dinamicas no ejecutadas.' }
    else {
        & $testExecutable $projectRoot
        if ($LASTEXITCODE -ne 0) { throw 'Fallaron las validaciones locales de Fases 5-6.' }
    }
}
finally { [IO.Directory]::Delete($testDirectory, $true) }
