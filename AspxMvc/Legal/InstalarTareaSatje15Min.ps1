# Script de registro de tarea programada en Windows (NO ejecutar hasta el despliegue en servidor)
param(
    [string]$TaskName = "NumerosLegal_SatjeSync_15Min",
    [string]$ExePath = (Join-Path (Split-Path -Parent $PSScriptRoot) "bin\SatjeSyncRunner.exe")
)

if (-not (Test-Path $ExePath)) {
    throw "No se encontró el ejecutable: $ExePath"
}

$action = New-ScheduledTaskAction -Execute $ExePath -WorkingDirectory (Split-Path -Parent $ExePath)
$trigger = New-ScheduledTaskTrigger -Once -At (Get-Date).AddMinutes(1) -RepetitionInterval (New-TimeSpan -Minutes 15)
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable -ExecutionTimeLimit (New-TimeSpan -Minutes 5) -MultipleInstances IgnoreNew
$principal = New-ScheduledTaskPrincipal -UserId "SYSTEM" -LogonType ServiceAccount -RunLevel Highest

Register-ScheduledTask -TaskName $TaskName -Action $action -Trigger $trigger -Settings $settings -Principal $principal -Force
Write-Host "Tarea programada '$TaskName' registrada correctamente cada 15 minutos."
