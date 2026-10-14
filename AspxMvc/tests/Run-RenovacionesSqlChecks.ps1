param([string]$DacDirectory='C:/Program Files (x86)/Microsoft Visual Studio/2019/Community/Common7/IDE/Extensions/Microsoft/SQLDB/DAC/150',
      [string]$RepositoryRoot=(Split-Path $PSScriptRoot -Parent))
$ErrorActionPreference='Stop'
if($PSVersionTable.PSEdition -eq 'Core'){
    $command='& {'+[IO.File]::ReadAllText($PSCommandPath)+"} -DacDirectory '"+$DacDirectory.Replace("'","''")+"' -RepositoryRoot '"+$RepositoryRoot.Replace("'","''")+"'"
    & "$env:SystemRoot/System32/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -NonInteractive -Command $command
    if($LASTEXITCODE -ne 0){throw 'Fallaron las verificaciones SQL de Renovaciones.'}
    return
}
$ProgressPreference='SilentlyContinue'
$root=$RepositoryRoot
$dom=Join-Path $DacDirectory 'Microsoft.SqlServer.TransactSql.ScriptDom.dll'
Add-Type -Path $dom
[void][Reflection.Assembly]::LoadFrom((Join-Path $DacDirectory 'Microsoft.SqlServer.Dac.Extensions.dll'))
Add-Type -ReferencedAssemblies $dom -TypeDefinition @'
using System.Collections.Generic;
using Microsoft.SqlServer.TransactSql.ScriptDom;
public sealed class RenovacionesSqlTables : TSqlFragmentVisitor {
    public readonly List<CreateTableStatement> Tables = new List<CreateTableStatement>();
    public override void ExplicitVisit(CreateTableStatement node) { Tables.Add(node); }
}
'@
$parser=New-Object Microsoft.SqlServer.TransactSql.ScriptDom.TSql150Parser($false)
$generator=New-Object Microsoft.SqlServer.TransactSql.ScriptDom.Sql150ScriptGenerator
$ddl=New-Object 'Collections.Generic.List[string]'
$selectionDdl=$null
$count=0
function Parse-Script([string]$text,[string]$name){
    $errors=$null
    $tree=$parser.Parse((New-Object IO.StringReader($text)),[ref]$errors)
    if($errors.Count){throw ($name+': '+(($errors | ForEach-Object{'línea '+$_.Line+': '+$_.Message}) -join '; '))}
    $tree
}
foreach($file in Get-ChildItem -LiteralPath (Join-Path $root 'db') -Filter '20261014_0*.sql'){
    $sql=[IO.File]::ReadAllText($file.FullName)
    $fragments=@((Parse-Script $sql $file.Name)); $count++
    foreach($match in [regex]::Matches($sql,"(?is)EXEC\s+sys\.sp_executesql\s+N'(?<sql>(?:[^']|'')*)'")){
        $fragments+=Parse-Script $match.Groups['sql'].Value.Replace("''", "'") ($file.Name+' / lote diferido')
        $count++
    }
    if($file.Name -match '_00[145]_'){
        foreach($fragment in $fragments){
            $visitor=New-Object RenovacionesSqlTables
            $fragment.Accept($visitor)
            foreach($table in $visitor.Tables){
                $text=''; $generator.GenerateScript($table,[ref]$text)
                $ddl.Add($text)
                if($table.SchemaObjectName.BaseIdentifier.Value -eq 'SC_RenovacionSeleccion'){$selectionDdl=$text}
            }
        }
    }
}
if(-not $selectionDdl){throw 'No se encontró la definición de SC_RenovacionSeleccion.'}
# Modelo DacFx en memoria: no abre conexiones ni ejecuta sentencias en SQL Server.
$options=New-Object Microsoft.SqlServer.Dac.Model.TSqlModelOptions
$complete=New-Object Microsoft.SqlServer.Dac.Model.TSqlModel([Microsoft.SqlServer.Dac.Model.SqlServerVersion]::Sql150,$options)
$missing=New-Object Microsoft.SqlServer.Dac.Model.TSqlModel([Microsoft.SqlServer.Dac.Model.SqlServerVersion]::Sql150,$options)
try{
    $missing.AddObjects($selectionDdl)
    $errors=@($missing.Validate() | Where-Object{$_.MessageType.ToString() -eq 'Error'})
    if(-not ($errors | Where-Object{$_.Message.Contains('SC_Renovacion')})){throw 'No se reprodujo la dependencia de la FK cuando falta la tabla base.'}
    $complete.AddObjects('CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int NOT NULL PRIMARY KEY);')
    foreach($table in $ddl){$complete.AddObjects($table)}
    $errors=@($complete.Validate() | Where-Object{$_.MessageType.ToString() -eq 'Error'})
    if($errors.Count){throw (($errors | ForEach-Object{$_.Message}) -join [Environment]::NewLine)}
    Write-Output "$count lotes SQL con sintaxis correcta. Dependencia de FK reproducida sin tabla base y resuelta con el esquema 001 + 004. Sin conexión ni ejecución SQL."
}finally{
    $missing.Dispose(); $complete.Dispose()
}
