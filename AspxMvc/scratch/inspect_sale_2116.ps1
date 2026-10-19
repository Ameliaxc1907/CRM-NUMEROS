$connStr = "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;"
$conn = New-Object System.Data.SqlClient.SqlConnection($connStr)
$conn.Open()

$cmd = $conn.CreateCommand()
$cmd.CommandText = "SELECT * FROM GTCLIENTESSERVICIOS WHERE sec = 2116"
$r = $cmd.ExecuteReader()
while ($r.Read()) {
    for ($i = 0; $i -lt $r.FieldCount; $i++) {
        $val = $r[$i]
        if ($val -ne [DBNull]::Value -and $val -ne $null -and $val -ne "") {
            Write-Host "$($r.GetName($i)) = $val"
        }
    }
}
$r.Close()
$conn.Close()
