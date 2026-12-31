param([switch]$SkipBuild)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (!$SkipBuild) {
    $msbuild = 'C:\Program Files (x86)\Microsoft Visual Studio\2019\Community\MSBuild\Current\Bin\MSBuild.exe'
    & $msbuild (Join-Path $projectRoot 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /v:quiet /nologo /clp:ErrorsOnly
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del proyecto.' }
}

$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('asistencia_p2_checks_' + [Guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path $testRoot | Out-Null
    foreach ($dll in (Get-ChildItem -LiteralPath (Join-Path $projectRoot 'bin') -Filter '*.dll')) {
        Copy-Item -LiteralPath $dll.FullName -Destination (Join-Path $testRoot $dll.Name)
    }
    $exe = Join-Path $testRoot 'AsistenciaPrioridad2Checks.exe'
    $csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $refs = @(
        (Join-Path $testRoot 'AspxMvc.dll'),
        (Join-Path $testRoot 'System.Web.Mvc.dll'),
        'System.Web.dll',
        'System.Data.dll',
        'System.Configuration.dll',
        'System.Core.dll'
    )
    $refArgs = $refs | ForEach-Object { "/r:$_" }
    & $csc /nologo "/out:$exe" @refArgs (Join-Path $PSScriptRoot 'AsistenciaPrioridad2Checks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de pruebas Prioridad 2.' }

    $localConn = 'Data Source=localhost;Initial Catalog=db_aab800_numerosacesores_ensayo_2027;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=True'
    @"
<configuration>
  <connectionStrings>
    <add name="TFacturacionConnectionString1" connectionString="$localConn" providerName="System.Data.SqlClient" />
    <add name="DB_9AE444_facturacionAvConnectionString" connectionString="$localConn" providerName="System.Data.SqlClient" />
  </connectionStrings>
</configuration>
"@ | Set-Content -LiteralPath ($exe + '.config') -Encoding UTF8

    & $exe $projectRoot
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las pruebas de Prioridad 2.' }
}
finally {
    if (Test-Path -LiteralPath $testRoot) {
        Remove-Item -LiteralPath $testRoot -Recurse -Force -ErrorAction SilentlyContinue
    }
}
