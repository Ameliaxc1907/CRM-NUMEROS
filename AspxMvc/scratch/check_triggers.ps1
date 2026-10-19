$connStr = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT COLUMNPROPERTY(OBJECT_ID('GTCLIENTESSERVICIOS'), 'sec', 'IsIdentity')"
$isId = $cmd.ExecuteScalar()
Write-Host "sec IsIdentity: $isId"

$cmd.CommandText = "SELECT name FROM sys.triggers WHERE parent_id = OBJECT_ID('GTCLIENTESSERVICIOS')"
$r = $cmd.ExecuteReader()
while ($r.Read()) {
    Write-Host "Trigger on GTCLIENTESSERVICIOS: $($r[0])"
}
$r.Close()

$conn.Close()
