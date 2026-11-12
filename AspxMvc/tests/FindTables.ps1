$connStr = 'Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;'
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()
$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME LIKE '%ORDEN%' OR TABLE_NAME LIKE '%ARRASTRE%' OR TABLE_NAME LIKE '%DEVOLUCION%'"
$r = $cmd.ExecuteReader()
while ($r.Read()) {
    Write-Output $r[0]
}
$r.Close()
$conn.Close()
