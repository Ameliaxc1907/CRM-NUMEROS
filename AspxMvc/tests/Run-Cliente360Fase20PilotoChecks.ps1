param([string]$ProjectPath = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'

function Find-CscPath {
    $candidates = @(
        'C:/Program Files/Microsoft Visual Studio/18/Community/MSBuild/Current/Bin/Roslyn/csc.exe',
        'C:/Program Files (x86)/Microsoft Visual Studio/2019/Community/MSBuild/Current/Bin/Roslyn/csc.exe',
        'C:/Program Files/Microsoft Visual Studio/2022/Community/MSBuild/Current/Bin/Roslyn/csc.exe'
    )
    foreach ($c in $candidates) { if (Test-Path $c) { return $c } }
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    if (Test-Path $vswhere) {
        $found = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\Roslyn\csc.exe' 2>$null | Select-Object -First 1
        if ($found -and (Test-Path $found)) { return $found }
    }
    throw 'No se encontro csc.exe.'
}

$taskTemp = Join-Path ([IO.Path]::GetTempPath()) ('CodexFase20_' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($taskTemp)
$taskDb = [IO.Path]::GetFileName($taskTemp)
$localMaster = 'Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;Connect Timeout=30'
$localDb = 'Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=' + $taskDb + ';Integrated Security=True'
$created = $false

function Invoke-LocalSql([string]$connectionString, [string]$sql) {
    if (!$connectionString.StartsWith('Data Source=(localdb)\')) { throw 'Solo se permite LocalDB.' }
    $connection = [System.Data.SqlClient.SqlConnection]::new($connectionString)
    try { $connection.Open(); $command = $connection.CreateCommand(); $command.CommandText = $sql; [void]$command.ExecuteNonQuery() }
    finally { $connection.Dispose() }
}

try {
    $csc = Find-CscPath
    $exe = Join-Path $taskTemp 'Fase20PilotoChecks.exe'
    $refs = @('System.Data.dll','System.Data.DataSetExtensions.dll','System.Configuration.dll','System.Core.dll','System.Web.dll')
    $arguments = @('/nologo','/target:exe',"/out:$exe") + @($refs | ForEach-Object { '/reference:' + $_ })
    & $csc @arguments (Join-Path $ProjectPath 'tests/Cliente360Fase20PilotoChecks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'No se compilaron las pruebas del piloto Fase 20.' }
    Invoke-LocalSql $localMaster ("CREATE DATABASE [$taskDb] ON (NAME=N'$taskDb',FILENAME=N'" + (Join-Path $taskTemp 'test.mdf').Replace("'","''") + "') LOG ON (NAME=N'${taskDb}_log',FILENAME=N'" + (Join-Path $taskTemp 'test.ldf').Replace("'","''") + "');")
    $created = $true
    [IO.File]::WriteAllText($exe + '.config','<configuration><connectionStrings><add name="DB_9AE444_facturacionAvConnectionString" providerName="System.Data.SqlClient" connectionString="' + $localDb + '" /></connectionStrings></configuration>')
    & $exe $ProjectPath
    if ($LASTEXITCODE -ne 0) { throw 'Fallo el piloto Fase 20.' }
} finally {
    if ($created) { Invoke-LocalSql $localMaster "ALTER DATABASE [$taskDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$taskDb];" }
    Remove-Item -LiteralPath $taskTemp -Recurse -Force -ErrorAction SilentlyContinue
}
