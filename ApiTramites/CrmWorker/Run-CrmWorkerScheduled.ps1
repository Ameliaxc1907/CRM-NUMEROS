[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'

$workerRoot = Split-Path -Parent $PSCommandPath
$webRoot = [System.IO.Path]::GetFullPath((Join-Path $workerRoot '..\..'))
$webConfigPath = Join-Path $webRoot 'Web.config'
$workerExePath = Join-Path $workerRoot 'ApiTramites.CrmWorker.exe'
$workerDllPath = Join-Path $workerRoot 'ApiTramites.CrmWorker.dll'

if (-not (Test-Path -LiteralPath $webConfigPath -PathType Leaf)) {
    throw "No se encontro Web.config en '$webRoot'."
}

[xml]$webConfig = Get-Content -LiteralPath $webConfigPath -Raw
$connectionEntry = @($webConfig.configuration.connectionStrings.add) |
    Where-Object { $_.name -eq 'DB_9AE444_facturacionAvConnectionString' } |
    Select-Object -First 1

if ($null -eq $connectionEntry -or [string]::IsNullOrWhiteSpace([string]$connectionEntry.connectionString)) {
    throw 'No se encontro la conexion DB_9AE444_facturacionAvConnectionString en Web.config.'
}

$connectionString = [string]$connectionEntry.connectionString
if ($connectionString.TrimStart().StartsWith('metadata=', [System.StringComparison]::OrdinalIgnoreCase)) {
    Add-Type -AssemblyName System.Data.Entity
    $entityConnection = New-Object System.Data.EntityClient.EntityConnectionStringBuilder -ArgumentList $connectionString
    $connectionString = $entityConnection.ProviderConnectionString
}

$documentsPath = Join-Path $webRoot 'Documentos\SeguimientoTramites'
$notificationPath = Join-Path $webRoot 'App_Data\CrmWorkerFinalizacion.json'
$chromeProfilePath = Join-Path $webRoot 'App_Data\CrmWorkerData\ChromeProfileSriCRM'
$logsPath = Join-Path $webRoot 'App_Data\CrmWorkerLogs'
$playwrightPath = Join-Path $workerRoot 'pw-browsers'

foreach ($directory in @($documentsPath, (Split-Path -Parent $notificationPath), $chromeProfilePath, $logsPath)) {
    if (-not (Test-Path -LiteralPath $directory -PathType Container)) {
        New-Item -ItemType Directory -Path $directory -Force | Out-Null
    }
}

$env:CRM_CONNECTION_STRING = $connectionString
$env:CRM_SEGUIMIENTO_DOCUMENTOS = $documentsPath
$env:CRM_WORKER_NOTIFICATION_FILE = $notificationPath
$env:CRM_CHROME_PROFILE_ROOT = $chromeProfilePath
$env:CRM_CHROME_HEADLESS = 'true'
$env:CRM_USE_BUNDLED_CHROMIUM = 'true'
$env:PLAYWRIGHT_BROWSERS_PATH = $playwrightPath

# La ejecucion programada siempre procesa todos los tramites activos.
$env:CRM_CLIENTE_FILTRO = ''
$env:CRM_TRAMITES_PAGINA = ''

$logPath = Join-Path $logsPath ('crm-worker-{0}.log' -f (Get-Date -Format 'yyyyMMdd'))
$startedAt = Get-Date
"[$($startedAt.ToString('yyyy-MM-dd HH:mm:ss'))] Inicio de ejecucion programada." |
    Out-File -LiteralPath $logPath -Append -Encoding utf8

Push-Location $workerRoot
try {
    if (Test-Path -LiteralPath $workerExePath -PathType Leaf) {
        & $workerExePath *>> $logPath
        $exitCode = $LASTEXITCODE
    }
    elseif (Test-Path -LiteralPath $workerDllPath -PathType Leaf) {
        & dotnet $workerDllPath *>> $logPath
        $exitCode = $LASTEXITCODE
    }
    else {
        throw "No se encontro el ejecutable del worker en '$workerRoot'."
    }
}
finally {
    Pop-Location
}

$finishedAt = Get-Date
"[$($finishedAt.ToString('yyyy-MM-dd HH:mm:ss'))] Fin de ejecucion programada. Codigo: $exitCode." |
    Out-File -LiteralPath $logPath -Append -Encoding utf8

exit $exitCode
