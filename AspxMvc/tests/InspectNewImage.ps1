Add-Type -AssemblyName System.Drawing
$img = [System.Drawing.Image]::FromFile('C:\Users\ameli\.gemini\antigravity\brain\71d5822d-1a88-4b27-ba1a-44cd77eecf79\.user_uploaded\media_1794502578116_f217280a.png')
Write-Output "Width: $($img.Width), Height: $($img.Height)"
$img.Dispose()
