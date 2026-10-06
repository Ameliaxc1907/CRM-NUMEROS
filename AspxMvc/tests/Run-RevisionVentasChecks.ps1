$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$testRoot = Join-Path ([IO.Path]::GetTempPath()) 'crm_revision_tests_0510'
$testBin = Join-Path $testRoot 'site\bin'
$database = 'CRM_Revision_20261005_Checks'
$connection = "Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=$database;Integrated Security=True;MultipleActiveResultSets=True;Encrypt=False"
$msbuild = 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Path $testBin -Force | Out-Null
& $msbuild (Join-Path $projectRoot 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /p:VisualStudioVersion=18.0 /v:quiet /nologo /clp:ErrorsOnly
if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del CRM' }
Get-ChildItem -LiteralPath (Join-Path $projectRoot 'bin') -Filter '*.dll' | Copy-Item -Destination $testBin

# Esquema mínimo de pruebas derivado del modelo real; nunca usa la conexión del CRM.
[xml]$model = Get-Content -LiteralPath (Join-Path $projectRoot 'Datos\Model1.edmx') -Raw
$namespaces = [Xml.XmlNamespaceManager]::new($model.NameTable)
$namespaces.AddNamespace('s', 'http://schemas.microsoft.com/ado/2009/11/edm/ssdl')
$tables = @('GTCLIENTESSERVICIOS','CLIENTES','GTSERVICIOS','Usuario','VENDEDOR','GTFLUJOESTADO','GTSERVICIODEVREQ','GTSERVICIOREQUISITOS','USUARIOTIPO','MENU','MENUACCESO','PERFILES')
$schema = foreach ($table in $model.SelectNodes('//s:EntityType', $namespaces)) {
    if ($tables -notcontains $table.GetAttribute('Name')) { continue }
    $columns = foreach ($column in $table.SelectNodes('s:Property', $namespaces)) {
        $type = [string]$column.Type
        $baseType = $type
        if ($type -in @('nvarchar','varchar','varbinary','nchar','char')) {
            $length = [string]$column.MaxLength
            if (!$length -or $length -eq 'Max') { $length = 'max' }
            $type += "($length)"
        }
        if ($type -in @('decimal','numeric')) { $type += "($($column.Precision),$($column.Scale))" }
        $default = '0'
        if ($baseType -in @('nvarchar','varchar','nchar','char','text','ntext')) { $default = "''" }
        if ($baseType -in @('datetime','date','smalldatetime','datetime2')) { $default = "'20261005'" }
        if ($baseType -eq 'uniqueidentifier') { $default = 'NEWID()' }
        $nullable = ' NULL'
        if ($column.Nullable -eq 'false' -and $baseType -notin @('timestamp','rowversion','binary','varbinary','image')) {
            $nullable = " NOT NULL DEFAULT ($default)"
        }
        "[$($column.GetAttribute('Name'))] $type$nullable"
    }
    "CREATE TABLE dbo.[$($table.GetAttribute('Name'))] ($($columns -join ','));"
}
$schema += 'CREATE TABLE GTORDENESDEVOLUCIONES(Id INT IDENTITY PRIMARY KEY,VentaId INT NOT NULL UNIQUE,Estado VARCHAR(30),FechaDesde DATE,FechaHasta DATE,FechaCreacion DATETIME,CreadoPor INT,FechaActualizacion DATETIME,ActualizadoPor INT);'
$history = Get-Content -LiteralPath (Join-Path $projectRoot 'db\20261005_002_historial_devueltas.sql') -Raw
$schema += ($history.Split(@('DECLARE @Padre'), [StringSplitOptions]::None)[0]).Replace('BEGIN TRANSACTION;', '')
$schema | Set-Content -LiteralPath (Join-Path $testRoot 'schema.sql') -Encoding UTF8
& SqlLocalDB start MSSQLLocalDB | Out-Null
$databaseCreated = & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -Q "SET NOCOUNT ON; IF DB_ID(N'$database') IS NULL BEGIN CREATE DATABASE [$database]; SELECT 1; END ELSE SELECT 0;" -h -1 -W
if ($LASTEXITCODE -ne 0) { throw 'No se pudo preparar LocalDB' }
if (($databaseCreated -join '').Trim().StartsWith('1')) {
    & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $testRoot 'schema.sql')
    if ($LASTEXITCODE -ne 0) { throw 'Falló el esquema de pruebas' }
}
& sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20260923_003_gestion_facturacion_electronica.sql')
if ($LASTEXITCODE -ne 0) { throw 'Falló el esquema de gestión electrónica para las pruebas' }
1..2 | ForEach-Object {
    & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20261005_001_revision_ventas.sql')
    if ($LASTEXITCODE -ne 0) { throw 'Falló la migración o su segunda ejecución' }
}
$configuration = @"
<?xml version="1.0" encoding="utf-8"?><configuration><configSections><section name="entityFramework" type="System.Data.Entity.Internal.ConfigFile.EntityFrameworkSection, EntityFramework, Version=6.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089" requirePermission="false" /></configSections><connectionStrings><add name="DB_9AE444_facturacionAvConnectionString" providerName="System.Data.SqlClient" connectionString="$connection" /><add name="DB_9AE444_facturacionAvEntities" providerName="System.Data.EntityClient" connectionString="metadata=res://*/Datos.Model1.csdl|res://*/Datos.Model1.ssdl|res://*/Datos.Model1.msl;provider=System.Data.SqlClient;provider connection string=&quot;$connection&quot;" /></connectionStrings><entityFramework><providers><provider invariantName="System.Data.SqlClient" type="System.Data.Entity.SqlServer.SqlProviderServices, EntityFramework.SqlServer" /></providers></entityFramework></configuration>
"@
$executable = Join-Path $testBin 'RevisionChecks.exe'
$configuration | Set-Content -LiteralPath "$executable.config" -Encoding UTF8
& $compiler /nologo "/out:$executable" "/r:$testBin\AspxMvc.dll" /r:System.Data.dll /r:System.Web.dll /r:System.Web.Extensions.dll "/r:$testBin\EntityFramework.dll" "/r:$testBin\Telerik.Web.UI.dll" (Join-Path $PSScriptRoot 'RevisionVentasChecks.cs')
if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de comprobaciones' }
& $executable $connection
if ($LASTEXITCODE -ne 0) { throw 'Falló una comprobación' }
