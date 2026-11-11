$src = "C:\Users\pract\Documents\SistemaJuridico\cronograma_legal.xlsx"
$excel = New-Object -ComObject Excel.Application
$excel.Visible = $false
$wb = $excel.Workbooks.Open($src)
"HOJAS:"
foreach ($s in $wb.Worksheets) {
    "--- " + $s.Name + " ---"
    for ($r = 1; $r -le 40; $r++) {
        $arr = @()
        for ($c = 1; $c -le 16; $c++) {
            $arr += [string]$s.Cells.Item($r, $c).Text
        }
        $txt = $arr -join " | "
        if ($txt.Replace("|","").Trim() -ne "") {
            "R$r : $txt"
        }
    }
}
$wb.Close($false)
$excel.Quit()
[System.Runtime.InteropServices.Marshal]::ReleaseComObject($excel) | Out-Null
