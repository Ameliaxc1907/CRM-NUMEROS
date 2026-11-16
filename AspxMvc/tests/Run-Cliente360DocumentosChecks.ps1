param([string]$ProjectPath = (Split-Path $PSScriptRoot -Parent), [switch]$ConModeloFase2)
$ErrorActionPreference = 'Stop'
$taskTemp = Join-Path ([IO.Path]::GetTempPath()) ('CodexDocumentos360_' + [guid]::NewGuid().ToString('N'))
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
    $bin = Join-Path $ProjectPath 'bin'
    $exe = Join-Path $taskTemp 'Documentos360Checks.exe'
    $refs = @('System.Data.dll','System.Data.DataSetExtensions.dll','System.Configuration.dll','System.Core.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll',(Join-Path $bin 'EPPlus.dll'))
    $arguments = @('/nologo','/target:exe',"/out:$exe") + @($refs | ForEach-Object { '/reference:' + $_ })
    & 'C:/Program Files/Microsoft Visual Studio/18/Community/MSBuild/Current/Bin/Roslyn/csc.exe' @arguments (Join-Path $ProjectPath 'tests/Cliente360DocumentosChecks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'No se compilaron las pruebas.' }
    Invoke-LocalSql $localMaster ("CREATE DATABASE [$taskDb] ON (NAME=N'$taskDb',FILENAME=N'" + (Join-Path $taskTemp 'test.mdf').Replace("'","''") + "') LOG ON (NAME=N'${taskDb}_log',FILENAME=N'" + (Join-Path $taskTemp 'test.ldf').Replace("'","''") + "');")
    $created = $true
    [IO.File]::WriteAllText($exe + '.config','<configuration><connectionStrings><add name="DB_9AE444_facturacionAvConnectionString" providerName="System.Data.SqlClient" connectionString="' + $localDb + '" /></connectionStrings></configuration>')
    $checkArgs = @($bin, $taskTemp)
    if ($ConModeloFase2) { $checkArgs += Join-Path $ProjectPath 'db/20261116_001_cliente360_interacciones.sql' }
    & $exe @checkArgs
    if ($LASTEXITCODE -ne 0) { throw 'Fallo la verificacion de documentos.' }
} finally {
    if ($created) { Invoke-LocalSql $localMaster "ALTER DATABASE [$taskDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$taskDb];" }
    $resolvedTemp = [IO.Path]::GetFullPath($taskTemp)
    if (!$resolvedTemp.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()),[StringComparison]::OrdinalIgnoreCase) -or ![IO.Path]::GetFileName($resolvedTemp).StartsWith('CodexDocumentos360_')) { throw 'Ruta temporal inesperada.' }
    Remove-Item -LiteralPath $resolvedTemp -Recurse -Force
}
