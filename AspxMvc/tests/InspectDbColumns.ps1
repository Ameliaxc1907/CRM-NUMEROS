$connStr = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

$tables = @('CLIENTES', 'GTCLIENTESSERVICIOS', 'GTORDENDEVOLUCION', 'GT_ARRASTRE_DECLARACIONES', 'GT_ARRASTRE_COMPROBANTES')
foreach ($tbl in $tables) {
    Write-Output "=== COLUMNS OF $tbl ==="
    $cmd = $conn.CreateCommand()
    $cmd.CommandText = "SELECT COLUMN_NAME, DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = '$tbl'"
    $r = $cmd.ExecuteReader()
    $cols = @()
    while ($r.Read()) {
        $cols += $r["COLUMN_NAME"]
    }
    $r.Close()
    Write-Output ($cols -join ", ")
}

$conn.Close()
