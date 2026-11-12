$connStr = 'Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;'
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

$tables = @('GTORDENESDEVOLUCIONES', 'GTArrastreIvaPeriodo', 'GTArrastreIvaComprobante')
foreach ($t in $tables) {
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = "SELECT COLUMN_NAME, DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = '$t'"
    $r = $cmd.ExecuteReader()
    Write-Output "=== COLUMNS OF $t ==="
    while ($r.Read()) {
        Write-Output "$($r[0]) ($($r[1]))"
    }
    $r.Close()
}

$conn.Close()
