$log = "C:\Users\ameli\.gemini\antigravity\brain\71d5822d-1a88-4b27-ba1a-44cd77eecf79\.system_generated\tasks\task-12297.log"
if (-not (Test-Path $log)) { $log = "C:\Users\ameli\.gemini\antigravity\brain\71d5822d-1a88-4b27-ba1a-44cd77eecf79\.system_generated\steps\12297\output.txt" }
"Log: $log  ($((Get-Item $log).Length) bytes)"
$lines = Get-Content $log
"Total lineas: " + $lines.Count
"=== Peticiones a AnalisisArrastre / POST / descargas ==="
for ($i=0; $i -lt $lines.Count; $i++) {
  if ($lines[$i] -match 'AnalisisArrastre|"POST"|\.docx|Error|error|Exception|exited|terminated|Stopping') { "{0}: {1}" -f $i, $lines[$i].Substring(0,[Math]::Min(260,$lines[$i].Length)) }
}
"=== Ultimas 8 lineas ==="
$lines | Select-Object -Last 8
