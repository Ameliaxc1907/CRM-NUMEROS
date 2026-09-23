[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)]
    [string]$WebRoot,

    [string]$TaskName = 'NumAs CRM - Worker de Tramites',

    [switch]$CurrentUser
)

$ErrorActionPreference = 'Stop'

$resolvedWebRoot = (Resolve-Path -LiteralPath $WebRoot).Path
$workerRoot = Join-Path $resolvedWebRoot 'App_Data\CrmWorker'
$workerExePath = Join-Path $workerRoot 'ApiTramites.CrmWorker.exe'
$runnerSourcePath = Join-Path $PSScriptRoot 'Run-CrmWorkerScheduled.ps1'
$runnerTargetPath = Join-Path $workerRoot 'Run-CrmWorkerScheduled.ps1'
$webConfigPath = Join-Path $resolvedWebRoot 'Web.config'

if (-not (Test-Path -LiteralPath $workerRoot -PathType Container)) {
    throw "No se encontro el directorio publicado del worker: '$workerRoot'."
}

if (-not (Test-Path -LiteralPath $workerExePath -PathType Leaf)) {
    throw "No se encontro el ejecutable publicado: '$workerExePath'."
}

if (-not (Test-Path -LiteralPath $webConfigPath -PathType Leaf)) {
    throw "No se encontro Web.config en '$resolvedWebRoot'."
}

if (-not (Test-Path -LiteralPath $runnerSourcePath -PathType Leaf)) {
    throw "No se encontro el lanzador: '$runnerSourcePath'."
}

if (-not [string]::Equals(
        [System.IO.Path]::GetFullPath($runnerSourcePath),
        [System.IO.Path]::GetFullPath($runnerTargetPath),
        [System.StringComparison]::OrdinalIgnoreCase)) {
    Copy-Item -LiteralPath $runnerSourcePath -Destination $runnerTargetPath -Force
}

$quotedRunnerPath = '"{0}"' -f $runnerTargetPath
$actionArguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File $quotedRunnerPath"
$action = New-ScheduledTaskAction `
    -Execute 'powershell.exe' `
    -Argument $actionArguments `
    -WorkingDirectory $workerRoot

$trigger = New-ScheduledTaskTrigger -Daily -At '09:10'
if ($CurrentUser) {
    $taskUser = [System.Security.Principal.WindowsIdentity]::GetCurrent().Name
    $principal = New-ScheduledTaskPrincipal `
        -UserId $taskUser `
        -LogonType Interactive `
        -RunLevel Limited
}
else {
    $principal = New-ScheduledTaskPrincipal `
        -UserId 'SYSTEM' `
        -LogonType ServiceAccount `
        -RunLevel Highest
}

$settings = New-ScheduledTaskSettingsSet `
    -StartWhenAvailable `
    -RunOnlyIfNetworkAvailable `
    -MultipleInstances IgnoreNew `
    -ExecutionTimeLimit (New-TimeSpan -Hours 6) `
    -RestartCount 2 `
    -RestartInterval (New-TimeSpan -Minutes 10) `
    -AllowStartIfOnBatteries `
    -DontStopIfGoingOnBatteries

Register-ScheduledTask `
    -TaskName $TaskName `
    -Description 'Ejecuta diariamente el worker de seguimiento para todos los tramites activos.' `
    -Action $action `
    -Trigger $trigger `
    -Principal $principal `
    -Settings $settings `
    -Force | Out-Null

$registeredTask = Get-ScheduledTask -TaskName $TaskName
$registeredTrigger = $registeredTask.Triggers | Select-Object -First 1

[pscustomobject]@{
    TaskName = $registeredTask.TaskName
    State = $registeredTask.State
    RunAs = $registeredTask.Principal.UserId
    Schedule = $registeredTrigger.StartBoundary
    Runner = $runnerTargetPath
}
