$connStr = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'ClienteEfactVinculo'"
$r = $cmd.ExecuteReader()
$cols = @()
while ($r.Read()) { $cols += $r[0] }
$r.Close()
Write-Host "Cols ClienteEfactVinculo: $($cols -join ', ')"

$cmd.CommandText = "SELECT * FROM ClienteEfactVinculo WHERE ClienteId = 5411"
$r = $cmd.ExecuteReader()
while ($r.Read()) {
    $row = @()
    for ($i = 0; $i -lt $r.FieldCount; $i++) { $row += "$($r.GetName($i))=$($r[$i])" }
    Write-Host "Vinculo 5411: $($row -join ' | ')"
}
$r.Close()

$cmd.CommandText = "SELECT COLUMN_NAME FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'GTSERVICIOS'"
$r = $cmd.ExecuteReader()
$cols = @()
while ($r.Read()) { $cols += $r[0] }
$r.Close()
Write-Host "Cols GTSERVICIOS: $($cols -join ', ')"

$cmd.CommandText = "SELECT idServicio, descripcion FROM GTSERVICIOS WHERE descripcion LIKE '%FACTURA%'"
$r = $cmd.ExecuteReader()
while ($r.Read()) {
    Write-Host "Servicio: $($r[0]) | $($r[1])"
}
$r.Close()

$conn.Close()
