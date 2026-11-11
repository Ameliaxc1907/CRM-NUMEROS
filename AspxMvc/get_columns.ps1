$src = "C:\Users\pract\Documents\SistemaJuridico\cronograma_legal.xlsx"
$excel = New-Object -ComObject Excel.Application
$excel.Visible = $false
$wb = $excel.Workbooks.Open($src)
$s = $wb.Worksheets.Item("Cronograma Gantt")
"COLUMNAS FILA 4:"
for ($c = 1; $c -le 35; $c++) {
    $t = $s.Cells.Item(4, $c).Text
    if ($t -ne "") {
        "Col $c : $t"
    }
}
$wb.Close($false)
$excel.Quit()
[System.Runtime.InteropServices.Marshal]::ReleaseComObject($excel) | Out-Null
