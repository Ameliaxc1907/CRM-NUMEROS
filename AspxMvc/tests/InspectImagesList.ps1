Get-ChildItem -Path "C:\Users\ameli\.gemini\antigravity\brain\71d5822d-1a88-4b27-ba1a-44cd77eecf79\.user_uploaded" | 
    Sort-Object LastWriteTime -Descending | 
    Select-Object -First 5 Name, Length, LastWriteTime
