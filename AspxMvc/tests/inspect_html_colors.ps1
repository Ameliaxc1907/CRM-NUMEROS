$htmlPath = 'c:\Users\ameli\source\repos\CRM\AspxMvc\Documentos\OrdenesDevoluciones\1027\ENTREGABLES_ARRASTRE\test_word_export.html'
$html = Get-Content -Path $htmlPath -Raw -Encoding UTF8

# Look at body styles, div styles, table styles, background colors
Write-Host "Length: $($html.Length)"
if ($html -match '<body[^>]*>') {
    Write-Host "BODY TAG: $($Matches[0])"
}

# Look for color, background, #
$matches = [regex]::Matches($html, '(?:background|color|bgcolor)\s*[:=]\s*[^;"]+')
Write-Host "Colors found in HTML: $($matches.Count)"
$colors = @{}
foreach ($m in $matches) {
    $val = $m.Value.Trim()
    $colors[$val] = [int]$colors[$val] + 1
}
foreach ($k in $colors.Keys) {
    Write-Host "$k : $($colors[$k])"
}
