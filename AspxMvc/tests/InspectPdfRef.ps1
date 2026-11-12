$pdfPath = 'C:\Users\ameli\.gemini\antigravity\brain\4f6b6127-9b0a-4926-8ae1-e2cc8f2970ce\.user_uploaded\media_1794506733937_318b5517.pdf'
$bytes = [System.IO.File]::ReadAllBytes($pdfPath)
$text = [System.Text.Encoding]::ASCII.GetString($bytes)
Write-Host "Length: $($bytes.Length)"
if ($text -match '/Producer \((.*?)\)') { Write-Host "Producer: $($matches[1])" }
if ($text -match '/Creator \((.*?)\)') { Write-Host "Creator: $($matches[1])" }
if ($text -match '/MediaBox \[(.*?)\]') { Write-Host "MediaBox: $($matches[1])" }
Write-Host "Fonts:"
[regex]::Matches($text, '/BaseFont /([A-Za-z0-9_\-\+]+)') | ForEach-Object { Write-Host $_.Groups[1].Value } | Select-Object -Unique
