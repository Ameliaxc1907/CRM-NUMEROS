param([string]$ProjectRoot = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -eq 'Core') {
    & "$env:SystemRoot/System32/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -NonInteractive -ExecutionPolicy Bypass -File $PSCommandPath -ProjectRoot $ProjectRoot
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las pruebas de cobro y liquidacion.' }
    return
}
$testId = [Guid]::NewGuid().ToString('N')
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('CodexCobroDev_' + $testId)
$connection = "Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CodexCobroDev_$testId;Integrated Security=True;Connect Timeout=30"
try {
    [void][IO.Directory]::CreateDirectory($testRoot)
    Get-ChildItem -LiteralPath (Join-Path $ProjectRoot 'bin') -Filter '*.dll' | Copy-Item -Destination $testRoot
    $exe = Join-Path $testRoot 'Checks.exe'
    [IO.File]::WriteAllText($exe + '.config', '<configuration><connectionStrings><add name="DB_9AE444_facturacionAvConnectionString" providerName="System.Data.SqlClient" connectionString="' + $connection + '" /></connectionStrings></configuration>')
    & 'C:/Program Files/Microsoft Visual Studio/18/Community/MSBuild/Current/Bin/Roslyn/csc.exe' /nologo /target:exe "/out:$exe" "/r:$testRoot/AspxMvc.dll" /r:System.Data.dll /r:System.Configuration.dll /r:System.Web.dll /r:System.Core.dll (Join-Path $ProjectRoot 'tests/DevolucionesCobroChecks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'No se compilaron las pruebas.' }
    & $exe
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las pruebas SQL aisladas de devoluciones.' }
} finally {
    $resolved = [IO.Path]::GetFullPath($testRoot)
    $temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
    if (!$resolved.StartsWith($temp,[StringComparison]::OrdinalIgnoreCase) -or [IO.Path]::GetFileName($resolved) -ne ('CodexCobroDev_' + $testId)) { throw 'Ruta temporal inesperada.' }
    if (Test-Path -LiteralPath $resolved) { Remove-Item -LiteralPath $resolved -Recurse -Force }
}
