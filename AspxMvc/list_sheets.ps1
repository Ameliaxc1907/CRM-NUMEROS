$src = "C:\Users\pract\Documents\SistemaJuridico\cronograma_legal.xlsx"
$excel = New-Object -ComObject Excel.Application
$excel.Visible = $false
$wb = $excel.Workbooks.Open($src)
"HOJAS DEL LIBRO:"
foreach ($s in $wb.Worksheets) {
    $s.Name
}
$wb.Close($false)
$excel.Quit()
[System.Runtime.InteropServices.Marshal]::ReleaseComObject($excel) | Out-Null
