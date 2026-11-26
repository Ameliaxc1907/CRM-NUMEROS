param([switch]$FrameworkWorker, [string]$TestId, [switch]$SoloCoordinador, [switch]$SoloFormasPago, [switch]$SoloCliente360, [switch]$SoloDatosElectronicos, [switch]$SoloConfiguracionIncompleta)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
if (!$TestId) { $TestId = [Guid]::NewGuid().ToString('N') }
if ($TestId -notmatch '^[0-9a-f]{32}$') { throw 'Identificador de pruebas inválido' }
$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('crm_revision_tests_' + $testId)
$testBin = Join-Path $testRoot 'site\bin'
$database = 'CRM_Revision_Checks_' + $testId
$connection = "Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=$database;Integrated Security=True;MultipleActiveResultSets=True;Encrypt=False"
$msbuild = 'C:\Program Files\Microsoft Visual Studio\18\Community\MSBuild\Current\Bin\MSBuild.exe'
$compiler = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!$FrameworkWorker) {
    try {
        $workerArguments = @('-NoProfile','-File',$PSCommandPath,'-FrameworkWorker','-TestId',$TestId)
        if ($SoloCoordinador) { $workerArguments += '-SoloCoordinador' }
        if ($SoloFormasPago) { $workerArguments += '-SoloFormasPago' }
        if ($SoloCliente360) { $workerArguments += '-SoloCliente360' }
        if ($SoloConfiguracionIncompleta) { $workerArguments += '-SoloConfiguracionIncompleta' }
        if ($SoloDatosElectronicos) { $workerArguments += '-SoloDatosElectronicos' }
        & 'C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe' @workerArguments
        if ($LASTEXITCODE -ne 0) { throw 'Falló una comprobación' }
    } finally {
        $resolvedTestRoot = [IO.Path]::GetFullPath($testRoot)
        $resolvedTemp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
        if ($resolvedTestRoot.StartsWith($resolvedTemp, [StringComparison]::OrdinalIgnoreCase) -and (Split-Path -Leaf $resolvedTestRoot) -eq ('crm_revision_tests_' + $TestId)) {
            if (Test-Path -LiteralPath $resolvedTestRoot) { Remove-Item -LiteralPath $resolvedTestRoot -Recurse -Force }
        }
    }
    return
}
try {
New-Item -ItemType Directory -Path $testBin -Force | Out-Null
& $msbuild (Join-Path $projectRoot 'AspxMvc.csproj') /t:Build /p:Configuration=Debug /p:VisualStudioVersion=18.0 /v:quiet /nologo /clp:ErrorsOnly
if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación del CRM' }
Get-ChildItem -LiteralPath (Join-Path $projectRoot 'bin') -Filter '*.dll' | Copy-Item -Destination $testBin

# Esquema mínimo de pruebas derivado del modelo real; nunca usa la conexión del CRM.
[xml]$model = Get-Content -LiteralPath (Join-Path $projectRoot 'Datos\Model1.edmx') -Raw
$namespaces = [Xml.XmlNamespaceManager]::new($model.NameTable)
$namespaces.AddNamespace('s', 'http://schemas.microsoft.com/ado/2009/11/edm/ssdl')
$tables = @('GTCLIENTESSERVICIOS','CLIENTES','GTSERVICIOS','Usuario','VENDEDOR','GTFLUJOESTADO','GTSERVICIODEVREQ','GTSERVICIOREQUISITOS','GTSERVICIOSAREAS','USUARIOTIPO','MENU','MENUACCESO','PERFILES','PERMISO','Mensajes','GTPAGOSERVICIOS')
if ($SoloCliente360) { $tables += @('CLIENTEPASSWORD','GTCONTACTOS','GTEMAILPARAM','GTTELEFONOSPARAM','GTCLIENTEPERIODSERV','GTINICIAL','GTANALISISTRAMITES','GTINGRESOS','GTINGRESODETALLE') }
$schema = foreach ($table in $model.SelectNodes('//s:EntityType', $namespaces)) {
    if ($tables -notcontains $table.GetAttribute('Name')) { continue }
    $columns = foreach ($column in $table.SelectNodes('s:Property', $namespaces)) {
        $type = [string]$column.Type
        if ($SoloCliente360 -and $type -eq 'int' -and (($column.GetAttribute('Name') -eq 'codCliente' -and $table.GetAttribute('Name') -eq 'CLIENTES') -or $column.GetAttribute('Name') -eq 'sec')) {
            "[$($column.GetAttribute('Name'))] int IDENTITY(1,1) NOT NULL PRIMARY KEY"
            continue
        }
        $baseType = $type
        if ($type -in @('nvarchar','varchar','varbinary','nchar','char')) {
            $length = [string]$column.MaxLength
            if (!$length -or $length -eq 'Max') { $length = 'max' }
            $type += "($length)"
        }
        if ($type -in @('decimal','numeric')) { $type += "($($column.Precision),$($column.Scale))" }
        if (($column.GetAttribute('Name') -eq 'sec' -and $table.GetAttribute('Name') -in @('GTSERVICIODEVREQ','GTSERVICIOREQUISITOS','GTSERVICIOSAREAS','GTFLUJOESTADO')) -or ($table.GetAttribute('Name') -eq 'Mensajes' -and $column.GetAttribute('Name') -eq 'MensajeID')) {
            "[$($column.GetAttribute('Name'))] int IDENTITY(1,1) NOT NULL PRIMARY KEY"
            continue
        }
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
$schema += 'CREATE TABLE CobranzaDocumento(IdDocumentoCartera INT IDENTITY PRIMARY KEY,OrigenDocumento NVARCHAR(50) NOT NULL,IdOrigen INT NULL);'
$schema += 'CREATE TABLE CobranzaPago(IdDocumentoCartera INT NOT NULL,MontoPagado DECIMAL(18,2) NOT NULL,Estado NVARCHAR(30) NOT NULL);'
$schema += 'CREATE TABLE EfactOperacion(FacturaId INT NULL,NumeroComprobante NVARCHAR(100) NULL,Estado NVARCHAR(40) NULL,EstadoSRI NVARCHAR(40) NULL,FacturaAutorizada BIT NULL,Mensaje NVARCHAR(1000) NULL,ActualizadoUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),Tipo NVARCHAR(40) NOT NULL);'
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
if ($SoloCliente360) {
    & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20260805_001_xperticia360_atenciones.sql')
    if ($LASTEXITCODE -ne 0) { throw 'Falló el esquema de Cliente 360 para las pruebas' }
}
& sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20260923_003_gestion_facturacion_electronica.sql')
if ($LASTEXITCODE -ne 0) { throw 'Falló el esquema de gestión electrónica para las pruebas' }
& sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -Q 'ALTER TABLE dbo.FacturacionElectronicaGestion ADD FechaAlerta DATE NULL;'
if ($LASTEXITCODE -ne 0) { throw 'Falló la columna de alerta de firma para las pruebas' }
& sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20261001_001_alerta_vencimiento_firma_electronica.sql')
if ($LASTEXITCODE -ne 0) { throw 'Falló el esquema de alertas de firma para las pruebas' }
foreach ($script in @('20261008_001_facturas_manuales.sql','20261008_002_campos_facturas_manuales.sql')) {
    & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot ('db\' + $script))
    if ($LASTEXITCODE -ne 0) { throw 'Falló el esquema de facturas para las pruebas' }
}
& sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20261013_001_historial_correo_y_requisitos_firma.sql')
if ($LASTEXITCODE -ne 0) { throw 'Falló el esquema de requisitos y correos para las pruebas' }
& sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20261013_003_estados_servicio_cliente.sql')
if ($LASTEXITCODE -ne 0) { throw 'Falló el esquema de estados de Servicio al Cliente' }
1..2 | ForEach-Object {
    & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20261005_001_revision_ventas.sql')
    if ($LASTEXITCODE -ne 0) { throw 'Falló la migración o su segunda ejecución' }
    & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20261123_001_configuracion_servicios_venta.sql')
    if ($LASTEXITCODE -ne 0) { throw 'Falló la migración de configuración de servicios' }
    & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20261126_001_estado_borrador_declaracion.sql')
    if ($LASTEXITCODE -ne 0) { throw 'Falló la migración de borradores de declaración' }
}
if ($SoloConfiguracionIncompleta) {
    & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -Q 'ALTER TABLE dbo.GTCLIENTESSERVICIOS ADD PRIMARY KEY (sec);'
    if ($LASTEXITCODE -ne 0) { throw 'Falló la clave de ventas de pruebas' }
    1..2 | ForEach-Object {
        & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20261126_002_borradores_declaracion.sql')
        if ($LASTEXITCODE -ne 0) { throw 'Falló el esquema de PDFs de borradores' }
        & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20261126_003_respuestas_borradores_declaracion.sql')
        if ($LASTEXITCODE -ne 0) { throw 'Falló el esquema de respuestas de borradores' }
    }
}
1..2 | ForEach-Object {
    & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20261015_001_datos_paquete_facturacion.sql')
    if ($LASTEXITCODE -ne 0) { throw 'Falló la migración de datos del paquete' }
    & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20261019_001_archivos_requisitos_paquete.sql')
    if ($LASTEXITCODE -ne 0) { throw 'Falló la migración de archivos de requisitos' }
    & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -d $database -i (Join-Path $projectRoot 'db\20261019_002_forma_pago_facturas.sql')
    if ($LASTEXITCODE -ne 0) { throw 'Falló la migración de formas de pago' }
}
$configuration = @"
<?xml version="1.0" encoding="utf-8"?><configuration><configSections><section name="entityFramework" type="System.Data.Entity.Internal.ConfigFile.EntityFrameworkSection, EntityFramework, Version=6.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089" requirePermission="false" /></configSections><connectionStrings><add name="DB_9AE444_facturacionAvConnectionString" providerName="System.Data.SqlClient" connectionString="$connection" /><add name="DB_9AE444_facturacionAvEntities" providerName="System.Data.EntityClient" connectionString="metadata=res://*/Datos.Model1.csdl|res://*/Datos.Model1.ssdl|res://*/Datos.Model1.msl;provider=System.Data.SqlClient;provider connection string=&quot;$connection&quot;" /></connectionStrings><entityFramework><providers><provider invariantName="System.Data.SqlClient" type="System.Data.Entity.SqlServer.SqlProviderServices, EntityFramework.SqlServer" /></providers></entityFramework></configuration>
"@
$executable = Join-Path $testBin 'RevisionChecks.dll'
$runtimeBindings = ([xml][IO.File]::ReadAllText((Join-Path $projectRoot 'Web.config'))).configuration.runtime.OuterXml
$configuration = $configuration.Replace('</configuration>', $runtimeBindings + '</configuration>')
$configuration | Set-Content -LiteralPath "$executable.config" -Encoding UTF8
& $compiler /nologo /target:library "/out:$executable" "/r:$testBin\AspxMvc.dll" /r:System.Data.dll /r:System.Web.dll /r:System.Web.Extensions.dll "/r:$testBin\EntityFramework.dll" "/r:$testBin\Telerik.Web.UI.dll" "/r:$testBin\MimeKit.dll" "/r:$testBin\MailKit.dll" (Join-Path $PSScriptRoot 'RevisionVentasChecks.cs') (Join-Path $PSScriptRoot 'Cliente360Checks.cs')
if ($LASTEXITCODE -ne 0) { throw 'Falló la compilación de comprobaciones' }
$setup = New-Object AppDomainSetup
$setup.ApplicationBase = $testBin
$setup.ConfigurationFile = "$executable.config"
$runnerType = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($executable)).GetType('RevisionChecksRunner')
$domain = [AppDomain]::CreateDomain('RevisionChecks', $null, $setup)
try {
    $runner = $domain.CreateInstanceFromAndUnwrap($executable, 'RevisionChecksRunner')
    $runnerArguments = New-Object object[] 2
    $runnerArguments[0] = [string]$connection
    $runnerArguments[1] = [string]$projectRoot
    $runnerMethod = if ($SoloCliente360) { 'RunCliente360' } elseif ($SoloConfiguracionIncompleta) { 'RunConfiguracionIncompleta' } elseif ($SoloDatosElectronicos) { 'RunDatosElectronicos' } elseif ($SoloFormasPago) { 'RunFormasPago' } elseif ($SoloCoordinador) { 'RunCoordinador' } else { 'Run' }
    if ($runnerType.GetMethod($runnerMethod).Invoke($runner, $runnerArguments) -ne 0) { throw 'Falló una comprobación' }
} finally { [AppDomain]::Unload($domain) }
} catch {
    Write-Error $_ -ErrorAction Continue
    throw
} finally {
    if ($database -match '^CRM_Revision_Checks_[0-9a-f]{32}$') {
        & sqlcmd -S '(localdb)\MSSQLLocalDB' -E -b -Q "IF DB_ID(N'$database') IS NOT NULL BEGIN ALTER DATABASE [$database] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$database]; END;" | Out-Null
    }
}
