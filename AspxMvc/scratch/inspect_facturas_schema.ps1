$connStr = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'FacturacionElectronicaFacturas'"
$r = $cmd.ExecuteReader()
while ($r.Read()) {
    Write-Host "$($r['COLUMN_NAME']) | $($r['DATA_TYPE']) ($($r['CHARACTER_MAXIMUM_LENGTH'])) | Nullable: $($r['IS_NULLABLE'])"
}
$r.Close()

$cmd.CommandText = "SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH, IS_NULLABLE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'EfactOperacion'"
$r = $cmd.ExecuteReader()
while ($r.Read()) {
    Write-Host "EfactOperacion: $($r['COLUMN_NAME']) | $($r['DATA_TYPE']) ($($r['CHARACTER_MAXIMUM_LENGTH'])) | Nullable: $($r['IS_NULLABLE'])"
}
$r.Close()

$conn.Close()
