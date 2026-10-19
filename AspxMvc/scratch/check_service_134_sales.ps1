$connStr = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT TOP 5 sec, idCliente, idServicio, valor, iva, total, Detalle, estado, estadoProceso FROM GTCLIENTESSERVICIOS WHERE idServicio = 134 ORDER BY sec DESC"
$r = $cmd.ExecuteReader()
while ($r.Read()) {
    Write-Host "Venta 134: sec=$($r[0]), cli=$($r[1]), val=$($r[3]), iva=$($r[4]), tot=$($r[5]), det=$($r[6]), est=$($r[7]), proc=$($r[8])"
}
$r.Close()
$conn.Close()
