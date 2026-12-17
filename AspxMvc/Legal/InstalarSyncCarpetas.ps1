param(
    [string]$RutaLocal = "\\servidor\servidor",
    [string]$UrlBase = "https://numeros.numericasoftware.com/Legal/CarpetasCompartidasOperacion.ashx",
    [string]$SyncToken = "LGL-SYNC-2026-9f4c8a1e7b3d2058"
)

$scriptPath = Join-Path $PSScriptRoot "SyncCarpetasCompartidas.ps1"
if (-not (Test-Path -LiteralPath $scriptPath)) {
    Write-Error "No se encontró SyncCarpetasCompartidas.ps1 en $PSScriptRoot"
    exit 1
}

$taskName = "LegalSyncCarpetasCompartidas"
$vbsPath = Join-Path $PSScriptRoot "SyncOculto.vbs"
$psArgs = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$scriptPath`" -RutaLocal `"$RutaLocal`" -UrlBase `"$UrlBase`" -SyncToken `"$SyncToken`""
$vbsContent = "CreateObject(""WScript.Shell"").Run ""powershell.exe " + ($psArgs -replace '"', '""') + """, 0, False"
Set-Content -Path $vbsPath -Value $vbsContent -Encoding ASCII

$action = New-ScheduledTaskAction -Execute "wscript.exe" -Argument "//B //Nologo `"$vbsPath`""
$trigger = New-ScheduledTaskTrigger -Once -At (Get-Date) -RepetitionInterval (New-TimeSpan -Minutes 1) -RepetitionDuration (New-TimeSpan -Days 3650)
$settings = New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -StartWhenAvailable -ExecutionTimeLimit (New-TimeSpan -Minutes 5)

Register-ScheduledTask -TaskName $taskName -Action $action -Trigger $trigger -Settings $settings -Force | Out-Null
Write-Host "Tarea programada '$taskName' registrada en modo 100% invisible (sin ventanas negras)."
