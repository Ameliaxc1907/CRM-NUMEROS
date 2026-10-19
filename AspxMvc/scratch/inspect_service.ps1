$connStr = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT * FROM GTSERVICIOS WHERE idServicio = 134"
$r = $cmd.ExecuteReader()
while ($r.Read()) {
    for ($i = 0; $i -lt $r.FieldCount; $i++) {
        Write-Host "$($r.GetName($i)) = $($r[$i])"
    }
}
$r.Close()

$cmd.CommandText = "SELECT TOP 1 usu_secuencial, usu_nombre FROM Usuario WHERE usu_estado = 'A' AND tipoUsuario = 2"
$r = $cmd.ExecuteReader()
if ($r.Read()) {
    Write-Host "Vendedor: $($r[0]) | $($r[1])"
}
$r.Close()

$cmd.CommandText = "SELECT TOP 1 usu_secuencial, usu_nombre FROM Usuario WHERE usu_estado = 'A' AND tipoUsuario = 5"
$r = $cmd.ExecuteReader()
if ($r.Read()) {
    Write-Host "ServicioCliente: $($r[0]) | $($r[1])"
}
$r.Close()

$conn.Close()
