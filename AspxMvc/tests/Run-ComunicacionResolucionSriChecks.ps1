$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$assembly = Join-Path $root 'bin\AspxMvc.dll'
if (!(Test-Path -LiteralPath $assembly)) { throw 'Compile AspxMvc.csproj antes de ejecutar las pruebas.' }

$testId = [Guid]::NewGuid().ToString('N')
$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\')
$dir = [IO.Path]::GetFullPath((Join-Path $temp ('CodexSriTest_' + $testId)))
if ([IO.Path]::GetDirectoryName($dir) -ne $temp -or [IO.Path]::GetFileName($dir) -ne ('CodexSriTest_' + $testId)) {
    throw 'La ruta temporal de las pruebas no es válida.'
}

try {
    [void][IO.Directory]::CreateDirectory($dir)
    Get-ChildItem -LiteralPath (Join-Path $root 'bin') -Filter '*.dll' | Copy-Item -Destination $dir
    $exe = Join-Path $dir 'Checks.exe'
    $cadena = 'Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=CodexComunicacionSri_' + $testId + ';Integrated Security=True;Connect Timeout=20'
    [IO.File]::WriteAllText($exe + '.config', @"
<configuration><connectionStrings>
    <add name="DB_9AE444_facturacionAvConnectionString" connectionString="$cadena"/>
    <add name="CalendarioLegalConnectionString" connectionString="$cadena"/>
</connectionStrings></configuration>
"@)
    $compiler = Join-Path $env:SystemRoot 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    & $compiler /nologo /target:exe "/out:$exe" "/r:$dir\AspxMvc.dll" /r:System.Configuration.dll /r:System.Data.dll /r:System.Core.dll /r:System.Data.DataSetExtensions.dll (Join-Path $PSScriptRoot 'ComunicacionResolucionSriChecks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'No se compilaron las pruebas de comunicaciones SRI.' }

    & $exe (Join-Path $root 'db\20261127_001_comunicacion_resoluciones_sri.sql')
    if ($LASTEXITCODE -ne 0) { throw 'Fallaron las pruebas de comunicaciones SRI.' }
}
finally {
    if ([IO.Directory]::Exists($dir)) { [IO.Directory]::Delete($dir, $true) }
}
