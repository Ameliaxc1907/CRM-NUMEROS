$f1 = "c:\Users\ameli\source\repos\CRM\AspxMvc\baseFormato\Plantilla_Carta_CD_SRI.docx"
$f2 = "C:\Users\ameli\.gemini\antigravity\brain\71d5822d-1a88-4b27-ba1a-44cd77eecf79\.user_uploaded\media_1794499351495_fb74bb90.docx"
$h1 = Get-FileHash -Path $f1
$h2 = Get-FileHash -Path $f2
Write-Output "Carta CD baseFormato: $($h1.Hash)"
Write-Output "Carta CD uploaded:    $($h2.Hash)"
Write-Output "Match: $($h1.Hash -eq $h2.Hash)"
