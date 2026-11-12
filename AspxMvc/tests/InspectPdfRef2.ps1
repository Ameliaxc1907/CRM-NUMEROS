$pdfPath = 'C:\Users\ameli\.gemini\antigravity\brain\4f6b6127-9b0a-4926-8ae1-e2cc8f2970ce\.user_uploaded\media_1794506733937_318b5517.pdf'
$bytes = [System.IO.File]::ReadAllBytes($pdfPath)
$text = [System.Text.Encoding]::ASCII.GetString($bytes)
[regex]::Matches($text, '(?s)<</.*?>') | Select-Object -First 10 | ForEach-Object { Write-Host $_.Value; Write-Host "---" }
