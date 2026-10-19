$connStr = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT * FROM FacturacionElectronicaGestion WHERE VentaId = 2116"
$r = $cmd.ExecuteReader()
while ($r.Read()) {
    $row = @()
    for ($i = 0; $i -lt $r.FieldCount; $i++) { $row += "$($r.GetName($i))=$($r[$i])" }
    Write-Host "FacturacionElectronicaGestion: $($row -join ' | ')"
}
$r.Close()

$cmd.CommandText = "SELECT * FROM FacturacionElectronicaFacturas WHERE VentaId = 2116"
$r = $cmd.ExecuteReader()
while ($r.Read()) {
    $row = @()
    for ($i = 0; $i -lt $r.FieldCount; $i++) { $row += "$($r.GetName($i))=$($r[$i])" }
    Write-Host "FacturacionElectronicaFacturas: $($row -join ' | ')"
}
$r.Close()

$cmd.CommandText = "SELECT * FROM FacturacionElectronicaGestionHistorial WHERE VentaId = 2116"
$r = $cmd.ExecuteReader()
while ($r.Read()) {
    $row = @()
    for ($i = 0; $i -lt $r.FieldCount; $i++) { $row += "$($r.GetName($i))=$($r[$i])" }
    Write-Host "FacturacionElectronicaGestionHistorial: $($row -join ' | ')"
}
$r.Close()

$cmd.CommandText = "SELECT * FROM EfactOperacion WHERE VentaId = 2116"
$r = $cmd.ExecuteReader()
while ($r.Read()) {
    $row = @()
    for ($i = 0; $i -lt $r.FieldCount; $i++) { $row += "$($r.GetName($i))=$($r[$i])" }
    Write-Host "EfactOperacion: $($row -join ' | ')"
}
$r.Close()

$conn.Close()
