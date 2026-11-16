param([string]$ProjectPath = (Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference = 'Stop'
$taskTemp = Join-Path ([IO.Path]::GetTempPath()) ('CodexSeguridad360_' + [guid]::NewGuid().ToString('N'))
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
    $exe = Join-Path $taskTemp 'Seguridad360Checks.exe'
    $refs = @('System.Data.dll','System.Data.DataSetExtensions.dll','System.Configuration.dll','System.Core.dll','System.Web.dll','System.Web.Extensions.dll')
    $arguments = @('/nologo','/target:exe',"/out:$exe") + @($refs | ForEach-Object { '/reference:' + $_ })
    & 'C:/Program Files/Microsoft Visual Studio/18/Community/MSBuild/Current/Bin/Roslyn/csc.exe' @arguments (Join-Path $ProjectPath 'tests/Cliente360SeguridadChecks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'No se compilaron las pruebas.' }
    Invoke-LocalSql $localMaster ("CREATE DATABASE [$taskDb] ON (NAME=N'$taskDb',FILENAME=N'" + (Join-Path $taskTemp 'test.mdf').Replace("'","''") + "') LOG ON (NAME=N'${taskDb}_log',FILENAME=N'" + (Join-Path $taskTemp 'test.ldf').Replace("'","''") + "');")
    $created = $true
    [IO.File]::WriteAllText($exe + '.config','<configuration><connectionStrings><add name="DB_9AE444_facturacionAvConnectionString" providerName="System.Data.SqlClient" connectionString="' + $localDb + '" /></connectionStrings></configuration>')
    & $exe $ProjectPath
    if ($LASTEXITCODE -ne 0) { throw 'Fallo la verificacion de seguridad.' }
} finally {
    if ($created) { Invoke-LocalSql $localMaster "ALTER DATABASE [$taskDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$taskDb];" }
    $resolvedTemp = [IO.Path]::GetFullPath($taskTemp)
    if (!$resolvedTemp.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()),[StringComparison]::OrdinalIgnoreCase) -or ![IO.Path]::GetFileName($resolvedTemp).StartsWith('CodexSeguridad360_')) { throw 'Ruta temporal inesperada.' }
    Remove-Item -LiteralPath $resolvedTemp -Recurse -Force
}
