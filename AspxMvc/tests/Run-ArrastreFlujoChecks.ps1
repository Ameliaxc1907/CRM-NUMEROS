param(
    [string]$ProjectPath = (Split-Path $PSScriptRoot -Parent),
    [switch]$Sql,
    [switch]$SkipLegacy
)

# SQL se prueba exclusivamente en una base temporal de LocalDB, nunca en el CRM configurado.
$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$ProjectPath = [IO.Path]::GetFullPath($ProjectPath)
$taskTemp = Join-Path ([IO.Path]::GetTempPath()) ('CodexArrastre_' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($taskTemp)
$taskDb = [IO.Path]::GetFileName($taskTemp)
$exe = Join-Path $taskTemp 'ArrastreChecks.exe'
$bin = Join-Path $ProjectPath 'bin'
$localMaster = 'Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=master;Integrated Security=True;Connect Timeout=30'
$localDb = 'Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=' + $taskDb + ';Integrated Security=True;MultipleActiveResultSets=True'
$created = $false

function Invoke-LocalSql([string]$connectionString, [string]$sql) {
    if (!$connectionString.StartsWith('Data Source=(localdb)\')) { throw 'Solo se permite LocalDB.' }
    $connection = [System.Data.SqlClient.SqlConnection]::new($connectionString)
    try {
        $connection.Open()
        foreach ($batch in [regex]::Split($sql, '(?im)^\s*GO\s*$')) {
            if ([string]::IsNullOrWhiteSpace($batch)) { continue }
            $command = $connection.CreateCommand()
            $command.CommandText = $batch
            $command.CommandTimeout = 60
            [void]$command.ExecuteNonQuery()
        }
    } finally { $connection.Dispose() }
}

try {
    $compiler = 'C:/Program Files/Microsoft Visual Studio/18/Community/MSBuild/Current/Bin/Roslyn/csc.exe'
    $references = @('System.Data.dll', 'System.Configuration.dll', 'System.Core.dll', 'System.Web.dll',
        (Join-Path $bin 'AspxMvc.dll'), (Join-Path $bin 'EPPlus.dll'))
    $arguments = @('/nologo', '/target:exe', "/out:$exe") + @($references | ForEach-Object { '/reference:' + $_ })
    & $compiler @arguments (Join-Path $ProjectPath 'tests/ArrastreFlujoChecks.cs')
    if ($LASTEXITCODE -ne 0) { throw 'No se compilaron las pruebas.' }
    if ($Sql) {
        Invoke-LocalSql $localMaster ("CREATE DATABASE [$taskDb] ON (NAME=N'$taskDb',FILENAME=N'" +
            (Join-Path $taskTemp 'test.mdf').Replace("'", "''") + "') LOG ON (NAME=N'${taskDb}_log',FILENAME=N'" +
            (Join-Path $taskTemp 'test.ldf').Replace("'", "''") + "');")
        $created = $true
        Invoke-LocalSql $localDb @'
CREATE TABLE dbo.Usuario(usu_secuencial int PRIMARY KEY,tipoUsuario int,usu_estado varchar(1));
INSERT dbo.Usuario VALUES(54,1,'A'),(55,2,'A');
CREATE TABLE dbo.GTCLIENTESSERVICIOS(sec int PRIMARY KEY,idServicio int,asignacionUsuario int,estadoProceso int,
    condicionesPago varchar(30),aprobacion varchar(80),estadoEliminado varchar(5),estado varchar(30),idCliente int,proceso varchar(100),NumCotizacion varchar(100));
INSERT dbo.GTCLIENTESSERVICIOS(sec,idServicio,estadoProceso,estado,idCliente) VALUES(2230,66,6,'PROCESADO',1);
CREATE TABLE dbo.GTSERVICIOS(idServicio int PRIMARY KEY,descripcion varchar(100));
INSERT dbo.GTSERVICIOS VALUES(66,'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS'),(67,'DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES');
CREATE TABLE dbo.GTCLIENTEGRUPOTERCERAEDAD(ClienteId int PRIMARY KEY,Grupo tinyint);
CREATE TABLE dbo.GTORDENESDEVOLUCIONES(Id int PRIMARY KEY,VentaId int,Estado varchar(30),FechaActualizacion datetime,ActualizadoPor int,
    ValorRecuperable decimal(18,2),ValorServicioPropuesto decimal(18,2),FechaDesde date,FechaHasta date);
INSERT dbo.GTORDENESDEVOLUCIONES(Id,VentaId,Estado,FechaDesde,FechaHasta) VALUES(31,2230,'PROCESAR','20240101','20240131');
CREATE TABLE dbo.GTOrdenDevolucionGestion(OrdenId int PRIMARY KEY,Etapa varchar(25),Departamento varchar(20),Aceptacion varchar(10),
    ResponsableAnalisisId int,UsuarioActualiza int,FechaActualizacion datetime,Observaciones nvarchar(2000),Evidencia nvarchar(500));
CREATE TABLE dbo.GTOrdenDevolucionHistorial(OrdenId int,Etapa varchar(25),Departamento varchar(20),Aceptacion varchar(10),
    ValorRecuperable decimal(18,2),ValorServicioPropuesto decimal(18,2),Observaciones nvarchar(2000),Evidencia nvarchar(500),UsuarioId int);
CREATE TABLE dbo.GTExpedienteDevolucionDocumento(Id int PRIMARY KEY);
'@
        foreach ($file in @('20261104_001_analisis_arrastre_iva_tablas.sql',
            '20261104_002_mayores_conciliacion_arrastre_iva.sql')) {
            Invoke-LocalSql $localDb ([IO.File]::ReadAllText((Join-Path $ProjectPath ('db/' + $file))))
        }
        [void][Reflection.Assembly]::LoadFrom((Join-Path $bin 'EntityFramework.dll'))
        $original = [xml][IO.File]::ReadAllText((Join-Path $ProjectPath 'Web.config'))
        $config = [xml]'<configuration><configSections><section name="entityFramework" type="System.Data.Entity.Internal.ConfigFile.EntityFrameworkSection, EntityFramework" requirePermission="false" /></configSections><connectionStrings /><entityFramework><providers><provider invariantName="System.Data.SqlClient" type="System.Data.Entity.SqlServer.SqlProviderServices, EntityFramework.SqlServer" /></providers></entityFramework></configuration>'
        foreach ($entry in $original.SelectNodes('/configuration/connectionStrings/add')) {
            $copy = $config.ImportNode($entry, $true)
            $value = $localDb
            if ($entry.GetAttribute('providerName') -eq 'System.Data.EntityClient') {
                $builder = [System.Data.Entity.Core.EntityClient.EntityConnectionStringBuilder]::new($entry.GetAttribute('connectionString'))
                $builder.set_ProviderConnectionString($localDb)
                $value = $builder.get_ConnectionString()
            }
            $copy.SetAttribute('connectionString', $value)
            [void]$config.SelectSingleNode('/configuration/connectionStrings').AppendChild($copy)
        }
        $config.Save($exe + '.config')
        if (!$SkipLegacy) {
            & $exe $ProjectPath legacy
            if ($LASTEXITCODE -ne 0) { throw 'Fallo la compatibilidad con la estructura anterior.' }
        }
        $migration = [IO.File]::ReadAllText((Join-Path $ProjectPath 'db/20261111_001_arrastre_fuentes_validaciones.sql'))
        Invoke-LocalSql $localDb $migration
        Invoke-LocalSql $localDb $migration
        & $exe $ProjectPath sql
        if ($LASTEXITCODE -ne 0) { throw 'Fallo la prueba del flujo SQL aislado.' }
        & $exe $ProjectPath cold
        if ($LASTEXITCODE -ne 0) { throw 'Fallo la lectura desde un proceso nuevo.' }
    } else {
        & $exe $ProjectPath
        if ($LASTEXITCODE -ne 0) { throw 'Fallo la prueba del motor.' }
    }
} finally {
    if ($created) { Invoke-LocalSql $localMaster "ALTER DATABASE [$taskDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$taskDb];" }
    $resolvedTemp = [IO.Path]::GetFullPath($taskTemp)
    if (!$resolvedTemp.StartsWith([IO.Path]::GetFullPath([IO.Path]::GetTempPath()), [StringComparison]::OrdinalIgnoreCase) -or
        ![IO.Path]::GetFileName($resolvedTemp).StartsWith('CodexArrastre_')) { throw 'Ruta temporal inesperada.' }
    Remove-Item -LiteralPath $resolvedTemp -Recurse -Force
}
