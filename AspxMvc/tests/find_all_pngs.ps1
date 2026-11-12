Get-ChildItem -Path "C:\Users\ameli\.gemini\antigravity\brain\71d5822d-1a88-4b27-ba1a-44cd77eecf79" -Recurse -Filter "*.png" | 
    Sort-Object LastWriteTime -Descending | 
    Select-Object -First 10 FullName, Length, LastWriteTime
